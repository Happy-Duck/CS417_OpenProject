using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Rishi {
	[System.Serializable]
	public class IslandRing {
		public string name = "Near";
		public float innerRadius = 120f;
		public float outerRadius = 450f;
		public int islandCount = 5;
		[Tooltip("Empty = generated on start. Otherwise generated when this id unlocks (e.g. a faster ship).")]
		public string unlockId;
	}

	// Scatters islands across the ocean in rings around home.
	// Ring 0 is built on start (the islands in immediate view); later rings and island types arrive with unlocks.
	public class WorldGenerator : MonoBehaviour {

		public static WorldGenerator Instance { get; private set; }

		[Tooltip("0 = random every run (the seed is logged so a good world can be replayed).")]
		[SerializeField] int seed = 0;
		[SerializeField] Transform home;
		[SerializeField] List<IslandTypeSO> islandTypes = new List<IslandTypeSO>();
		[SerializeField] List<IslandRing> rings = new List<IslandRing>();
		[SerializeField] float minSpacing = 150f;
		[Tooltip("The ocean loops at this size (see WorldWrap), so spacing is measured around the loop too.")]
		[SerializeField] Vector2 wrapSize = new Vector2(1600f, 1600f);
		[SerializeField] Transform islandsParent;
		[Tooltip("Trees, bushes, rocks and grass scattered over every island.")]
		[SerializeField] DecorSetSO decor;

		public int Seed => seed;
		public Vector3 Center { get; private set; }
		public Vector2 WrapSize => wrapSize;
		public IReadOnlyList<IslandRoot> Islands => islands;
		public bool Ready { get; private set; }

		public event System.Action<IslandRoot> IslandSpawned;

		private readonly List<IslandRoot> islands = new List<IslandRoot>();
		private readonly HashSet<int> builtRings = new HashSet<int>();

		public void Configure(Transform homePoint, List<IslandTypeSO> types, List<IslandRing> ringList, int fixedSeed) {
			home = homePoint;
			islandTypes = types;
			rings = ringList;
			seed = fixedSeed;
		}

		void Awake() {
			Instance = this;
			if (seed == 0) seed = System.Environment.TickCount & 0x7fffffff;
			Debug.Log("[WorldGenerator] seed " + seed);
			if (islandsParent == null) islandsParent = transform;
		}

		void OnEnable() {
			Unlocks.Unlocked += HandleUnlocked;
		}

		void OnDisable() {
			Unlocks.Unlocked -= HandleUnlocked;
		}

		IEnumerator Start() {
			Center = home != null ? home.position : transform.position;
			for (int i = 0; i < rings.Count; i++) {
				if (Unlocks.IsUnlocked(rings[i].unlockId)) yield return GenerateRing(i);
			}
			Ready = true;
		}

		private void HandleUnlocked(string id) {
			for (int i = 0; i < rings.Count; i++) {
				if (rings[i].unlockId == id) StartCoroutine(GenerateRing(i));
			}
			foreach (IslandTypeSO type in islandTypes) {
				if (type != null && type.unlockId == id) StartCoroutine(AddIslandsOfType(type, type.islandsAddedOnUnlock));
			}
		}

		private IEnumerator GenerateRing(int ringIndex) {
			if (!builtRings.Add(ringIndex)) yield break;
			IslandRing ring = rings[ringIndex];
			System.Random rng = new System.Random(Hash(seed, 1000 + ringIndex));
			for (int i = 0; i < ring.islandCount; i++) {
				if (!TryDart(rng, ring.innerRadius, ring.outerRadius, out Vector3 pos)) break;
				IslandTypeSO type = PickType(rng);
				if (type == null) break;
				Spawn(type, pos, rng);
				// one island per frame so start-up doesn't hitch
				yield return null;
			}
		}

		// newly unlocked island types get mixed into the sea right away
		private IEnumerator AddIslandsOfType(IslandTypeSO type, int count) {
			System.Random rng = new System.Random(Hash(seed, StableHash(type.name)));
			List<IslandRing> open = new List<IslandRing>();
			for (int i = 0; i < rings.Count; i++) if (builtRings.Contains(i)) open.Add(rings[i]);
			if (open.Count == 0) yield break;
			float outermost = open.Max(r => r.outerRadius);
			for (int i = 0; i < count; i++) {
				IslandRing ring = open[rng.Next(open.Count)];
				Vector3 pos;
				// no room left in the open waters: an unlock still has to show up, so look just beyond them
				bool placed = TryDart(rng, ring.innerRadius, ring.outerRadius, out pos)
					|| open.Any(r => TryDart(rng, r.innerRadius, r.outerRadius, out pos))
					|| TryDart(rng, outermost, outermost + minSpacing * 1.2f, out pos);
				if (!placed) {
					Debug.LogWarning("[WorldGenerator] no room for another " + type.displayName);
					continue;
				}
				Spawn(type, pos, rng);
				yield return null;
			}
		}

		// dart throwing: random points in the ring, rejected if too close to any island (Poisson-disc style)
		private bool TryDart(System.Random rng, float inner, float outer, out Vector3 pos) {
			for (int attempt = 0; attempt < 80; attempt++) {
				float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
				// sqrt keeps the density even across the ring's area
				float r = Mathf.Sqrt(Mathf.Lerp(inner * inner, outer * outer, (float)rng.NextDouble()));
				Vector3 p = Center + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
				if (IsClear(p)) {
					pos = p;
					return true;
				}
			}
			pos = Vector3.zero;
			return false;
		}

		// clear of the other islands, of the start, and of where the ship is now (an unlock mid-voyage must not
		// drop an island on top of it)
		private bool IsClear(Vector3 p) {
			if (WrapDelta(p, Center).magnitude < minSpacing * 0.6f) return false;
			if (home != null && WrapDelta(p, home.position).magnitude < minSpacing * 0.6f) return false;
			foreach (IslandRoot island in islands) {
				if (island == null) continue;
				if (WrapDelta(p, island.Center).magnitude < minSpacing) return false;
			}
			return true;
		}

		private IslandTypeSO PickType(System.Random rng) {
			float total = 0f;
			foreach (IslandTypeSO t in islandTypes) if (t != null && Unlocks.IsUnlocked(t.unlockId)) total += t.weight;
			if (total <= 0f) return null;
			double roll = rng.NextDouble() * total;
			foreach (IslandTypeSO t in islandTypes) {
				if (t == null || !Unlocks.IsUnlocked(t.unlockId)) continue;
				roll -= t.weight;
				if (roll <= 0) return t;
			}
			return null;
		}

		private void Spawn(IslandTypeSO type, Vector3 pos, System.Random rng) {
			if (type.islands.Count == 0) return;
			GameObject prefab = type.islands[rng.Next(type.islands.Count)];
			float yaw = (float)rng.NextDouble() * 360f;
			Vector3 at = new Vector3(pos.x, WaterLevel.Y, pos.z);
			GameObject obj = Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f), islandsParent);
			IslandRoot island = obj.GetComponent<IslandRoot>();
			if (island == null) {
				Debug.LogWarning("Island prefab " + prefab.name + " has no IslandRoot", obj);
				return;
			}
			int siteIndex = islands.Count;
			island.Build(type, Hash(seed, siteIndex), siteIndex, Center - at);
			// its own rng, so a slot roll changing with an unlock never reshuffles the plants
			if (decor != null) IslandDecor.Grow(island, decor, Hash(island.Seed, 0xDEC0));
			islands.Add(island);
			IslandSpawned?.Invoke(island);
		}

		// shortest offset from a to b on a looping ocean
		public Vector3 WrapDelta(Vector3 a, Vector3 b) {
			Vector3 d = b - a;
			d.y = 0f;
			if (wrapSize.x > 0f) d.x -= wrapSize.x * Mathf.Round(d.x / wrapSize.x);
			if (wrapSize.y > 0f) d.z -= wrapSize.y * Mathf.Round(d.z / wrapSize.y);
			return d;
		}

		public IslandRoot NearestIsland(Vector3 position) {
			IslandRoot best = null;
			float bestDist = float.MaxValue;
			foreach (IslandRoot island in islands) {
				if (island == null) continue;
				float d = WrapDelta(position, island.Center).magnitude;
				if (d < bestDist) {
					bestDist = d;
					best = island;
				}
			}
			return best;
		}

		public static int Hash(int a, int b) {
			unchecked {
				int h = (int)2166136261;
				h = (h ^ a) * 16777619;
				h = (h ^ b) * 16777619;
				h ^= h >> 13;
				return h & 0x7fffffff;
			}
		}

		// string.GetHashCode isn't stable between runs, this is
		public static int StableHash(string s) {
			unchecked {
				int h = (int)2166136261;
				foreach (char c in s) h = (h ^ c) * 16777619;
				return h & 0x7fffffff;
			}
		}
	}
}
