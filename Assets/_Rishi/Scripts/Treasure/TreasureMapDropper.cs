using UnityEngine;

namespace Rishi {
	// On a villager chest: once treasure maps are unlocked, breaking the chest also drops a map of this
	// island, and treasure gets buried somewhere on it to match.
	public class TreasureMapDropper : MonoBehaviour {

		[SerializeField] string unlockId = "treasure_maps";
		[SerializeField] TreasureMap mapPrefab;
		[SerializeField] DigMound moundPrefab;
		[Tooltip("The treasure is buried this far from the chest (m): a short walk, not the far end of a 500 m island.")]
		[SerializeField] Vector2 burialRange = new Vector2(30f, 90f);
		[Tooltip("If nothing in that band is dry, level and clear, look out to this far instead.")]
		[SerializeField] float maxBurialDistance = 150f;

		public void Configure(TreasureMap map, DigMound mound) {
			mapPrefab = map;
			moundPrefab = mound;
		}

		// hooked to Shatter.onBroken
		public void TryDrop() {
			if (!Unlocks.IsUnlocked(unlockId) || mapPrefab == null || moundPrefab == null) return;
			IslandRoot island = GetComponentInParent<IslandRoot>();
			if (island == null) return;

			DigMound mound = FindBuried(island);
			if (mound == null) {
				if (!RandomBurialSpot(island, out Vector3 spot)) return;
				mound = Instantiate(moundPrefab, spot, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), island.PropsRoot);
				mound.SetTreasure(true);
			}
			TreasureMap map = Instantiate(mapPrefab, transform.position + Vector3.up * 0.6f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
			map.gameObject.SetActive(true);
			map.Bind(island, mound.transform.position);
			LootDropper.Pop(map.gameObject, 2f);
		}

		private static DigMound FindBuried(IslandRoot island) {
			foreach (DigMound m in island.GetComponentsInChildren<DigMound>()) {
				if (m.HasTreasure && m.GetComponent<InstanceStats>().Get("Dig Progress") < 100f) return m;
			}
			return null;
		}

		// somewhere in a ring around the chest, so the X is a few teleports away (the usual band first, then wider)
		private bool RandomBurialSpot(IslandRoot island, out Vector3 spot) {
			return SpotInRing(island, burialRange.x, burialRange.y, out spot)
				|| SpotInRing(island, burialRange.x, Mathf.Max(burialRange.y, maxBurialDistance), out spot);
		}

		private bool SpotInRing(IslandRoot island, float inner, float outer, out Vector3 spot) {
			Bounds b = island.Ground.bounds;
			Vector3 c = transform.position;
			for (int i = 0; i < 60; i++) {
				Vector2 dir = Random.insideUnitCircle.normalized;
				// sqrt keeps the spots even across the ring's area
				float r = Mathf.Sqrt(Random.Range(inner * inner, outer * outer));
				Vector3 p = new Vector3(c.x + dir.x * r, b.max.y + 5f, c.z + dir.y * r);
				if (!island.Ground.Raycast(new Ray(p, Vector3.down), out RaycastHit hit, b.size.y + 20f)) continue;
				if (hit.point.y - island.SeaLevel < 0.4f || Vector3.Angle(hit.normal, Vector3.up) > 25f) continue;
				// not inside a hut or under a palm
				if (Physics.CheckSphere(hit.point + Vector3.up * 0.8f, 0.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
				spot = hit.point;
				return true;
			}
			spot = Vector3.zero;
			return false;
		}
	}
}
