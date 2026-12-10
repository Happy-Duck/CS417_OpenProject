using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// Root of an island variant prefab. Knows its ground, where you land, where a ship can dock,
	// and whether the player is standing on it.
	public class IslandRoot : MonoBehaviour {

		public static readonly List<IslandRoot> All = new List<IslandRoot>();

		[SerializeField] Collider ground;
		[SerializeField] Transform propsRoot;
		[SerializeField] Transform landing;
		[SerializeField] float playerCheckInterval = 0.25f;
		[Tooltip("Props, NPCs and pickups switch off when the player is this far beyond the island's edge (terrain stays). Saves a lot on Quest.")]
		[SerializeField] float activeMargin = 180f;

		public Collider Ground => ground;
		public Transform PropsRoot => propsRoot != null ? propsRoot : transform;
		public Transform Landing => landing;
		public Vector3 DockPoint { get; private set; }
		public IslandTypeSO Type { get; private set; }
		public int Seed { get; private set; }
		public int SiteIndex { get; private set; }
		public bool Explored { get; private set; }
		public bool PlayerOnIsland { get; private set; }
		public float SeaLevel => transform.position.y;

		public Vector3 Center {
			get {
				Vector3 c = ground.bounds.center;
				return new Vector3(c.x, SeaLevel, c.z);
			}
		}

		public float Radius => Mathf.Max(ground.bounds.extents.x, ground.bounds.extents.z);

		private float nextCheck = 0f;
		private Transform cam;

		public void SetParts(Collider groundCollider, Transform props, Transform landingPoint) {
			ground = groundCollider;
			propsRoot = props;
			landing = landingPoint;
		}

		void OnEnable() {
			All.Add(this);
		}

		void OnDisable() {
			All.Remove(this);
			if (PlayerOnIsland) {
				PlayerOnIsland = false;
				ExplorationEvents.RaiseIslandExited(gameObject);
			}
		}

		// called once by the WorldGenerator right after spawning
		public void Build(IslandTypeSO type, int seed, int siteIndex, Vector3 towardHome) {
			Type = type;
			Seed = seed;
			SiteIndex = siteIndex;
			name = (type != null ? type.displayName : "Island") + " #" + siteIndex;
			Physics.SyncTransforms();
			PlaceLandingAndDock(towardHome);
			if (type != null) IslandGenerator.Populate(this, type, new System.Random(seed));
		}

		// come in from open water toward the island along the line from home: the first dry ground is the
		// beach facing home (works for bays and crescents, where the middle of the island is water)
		private void PlaceLandingAndDock(Vector3 towardHome) {
			Vector3 dir = new Vector3(towardHome.x, 0f, towardHome.z);
			if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
			dir.Normalize();

			Vector3 lastDry = Center;
			bool foundShore = false;
			float[] tries = { 0f, 25f, -25f, 50f, -50f, 90f, -90f, 180f };
			foreach (float a in tries) {
				Vector3 d = Quaternion.Euler(0f, a, 0f) * dir;
				for (float r = Radius * 1.5f + 20f; r > 0f; r -= 1f) {
					if (GroundAt(Center + d * r, out RaycastHit h) && h.point.y - SeaLevel >= 0.4f) {
						lastDry = h.point;
						dir = d;
						foundShore = true;
						break;
					}
				}
				if (foundShore) break;
			}

			// a ship can anchor where the water off that beach gets deep
			Vector3 deep = lastDry + dir * 40f;
			for (float r = 0f; r < 150f; r += 1f) {
				Vector3 p = lastDry + dir * r;
				if (!GroundAt(p, out RaycastHit h) || h.point.y - SeaLevel < -2.5f) {
					deep = p + dir * 8f;
					break;
				}
			}
			DockPoint = new Vector3(deep.x, SeaLevel, deep.z);
			if (landing == null) return;

			// the beach is often a steep bank up to a plateau: walk inland until the ground is level
			Vector3 spot;
			if (!FindFlatGround(lastDry, -dir, out spot) && !NearestFlatGround(lastDry, out spot)) {
				spot = lastDry;
			}
			landing.position = spot;
			landing.rotation = Quaternion.LookRotation(-dir, Vector3.up);

			// the rowboat stays down on the beach where you'd actually come ashore
			Transform boat = landing.Find("Rowboat");
			if (boat != null) {
				// right at the waterline (sliding it sideways on a steep beach would drop it into the sea)
				Vector3 beach = lastDry;
				if (GroundAt(beach, out RaycastHit bh) && bh.point.y - SeaLevel > 0.1f) beach = bh.point;
				boat.position = beach + Vector3.up * 0.05f;
				boat.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, dir), Vector3.up);
			}
		}

		// Height of the highest island ground (beach or seabed) under a point. Only islands whose ground spans
		// the point are raycast, so it's cheap out at sea. Shared by the shore limit, drifting debris and the driftwood spawner.
		public static bool SeabedAt(Vector3 p, out float y) {
			y = float.NegativeInfinity;
			bool found = false;
			foreach (IslandRoot island in All) {
				if (island.ground == null) continue;
				Bounds b = island.ground.bounds;
				if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
				if (island.GroundAt(p, out RaycastHit hit) && hit.point.y > y) {
					y = hit.point.y;
					found = true;
				}
			}
			return found;
		}

		private bool GroundAt(Vector3 p, out RaycastHit hit) {
			return ground.Raycast(new Ray(new Vector3(p.x, ground.bounds.max.y + 5f, p.z), Vector3.down), out hit, ground.bounds.size.y + 20f);
		}

		// last resort: the level spot closest to the beach anywhere on the island
		private bool NearestFlatGround(Vector3 shore, out Vector3 spot) {
			Bounds b = ground.bounds;
			float best = float.MaxValue;
			spot = shore;
			for (float x = b.min.x; x <= b.max.x; x += 6f) {
				for (float z = b.min.z; z <= b.max.z; z += 6f) {
					if (!GroundAt(new Vector3(x, 0f, z), out RaycastHit hit)) continue;
					if (hit.point.y - SeaLevel < 0.5f || Vector3.Angle(hit.normal, Vector3.up) > 14f) continue;
					float d = (hit.point - shore).sqrMagnitude;
					if (d < best) {
						best = d;
						spot = hit.point;
					}
				}
			}
			return best < float.MaxValue;
		}

		private bool FindFlatGround(Vector3 shore, Vector3 inland, out Vector3 spot) {
			float[] angles = { 0f, 20f, -20f, 40f, -40f };
			foreach (float a in angles) {
				Vector3 d = Quaternion.Euler(0f, a, 0f) * inland;
				for (float step = 1f; step < 70f; step += 1.5f) {
					Vector3 p = shore + d * step;
					if (!GroundAt(p, out RaycastHit hit)) continue;
					if (hit.point.y - SeaLevel < 0.5f || Vector3.Angle(hit.normal, Vector3.up) > 14f) continue;
					// a little level patch, not just one flat triangle on a slope
					bool level = true;
					foreach (Vector3 o in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) {
						if (!GroundAt(p + o * 1.5f, out RaycastHit h2) || Mathf.Abs(h2.point.y - hit.point.y) > 0.45f) {
							level = false;
							break;
						}
					}
					if (!level) continue;
					spot = hit.point;
					return true;
				}
			}
			spot = shore;
			return false;
		}

		void Update() {
			if (Time.time < nextCheck) return;
			nextCheck = Time.time + playerCheckInterval;
			if (cam == null) {
				if (Camera.main == null) return;
				cam = Camera.main.transform;
			}

			bool onIsland = false;
			Vector3 c = cam.position;
			Vector3 flat = new Vector3(c.x - Center.x, 0f, c.z - Center.z);

			// far islands keep their terrain but park their props (with a little hysteresis)
			if (propsRoot != null) {
				float d = flat.magnitude;
				float limit = Radius + activeMargin;
				bool active = propsRoot.gameObject.activeSelf;
				if (active && d > limit + 20f) propsRoot.gameObject.SetActive(false);
				else if (!active && d < limit) propsRoot.gameObject.SetActive(true);
			}
			if (flat.magnitude < Radius + 2f) {
				// head is ~1.7m up, so the ground should be just below
				onIsland = ground.Raycast(new Ray(c, Vector3.down), out RaycastHit hit, 4f) && hit.point.y > SeaLevel - 0.5f;
			}

			if (onIsland == PlayerOnIsland) return;
			PlayerOnIsland = onIsland;
			if (onIsland) {
				Explored = true;
				ExplorationEvents.RaiseIslandEntered(gameObject);
			} else {
				ExplorationEvents.RaiseIslandExited(gameObject);
			}
		}

		void OnDrawGizmosSelected() {
			if (ground == null) return;
			Gizmos.color = Color.cyan;
			Gizmos.DrawWireSphere(DockPoint, 2f);
		}
	}
}
