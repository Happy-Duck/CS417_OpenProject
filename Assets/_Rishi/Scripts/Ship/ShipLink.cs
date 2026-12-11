using Dylan;
using Shared;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Rishi {
	// Ties the player to the ship they sail. Teleport or row ashore (RowAshore, from the ship's own rowboat, which it
	// stows on deck) and you step off it: the rig stops riding the ship and the ship stops, so it can't drag you across
	// the island. Teleport onto its deck, or row back (Board), and you ride it again. With no ship set it does nothing.
	// Runs right after XRI's body transformer has applied this frame's teleport, and before the ship moves.
	[DefaultExecutionOrder(-204)]
	public class ShipLink : MonoBehaviour {

		public static ShipLink Active { get; private set; }

		[Tooltip("The ship's root. Empty = no ship here, and this does nothing.")]
		[SerializeField] Transform ship;
		[Tooltip("Where rowing back puts you: on deck at the helm, facing the wheel.")]
		[SerializeField] Transform helmStation;
		[Tooltip("Dylan's autopilot, cancelled when you go ashore. Optional.")]
		[SerializeField] ShipAutopilot autopilot;
		[Tooltip("The shared ShipSpeed, set to 0 when you go ashore. Optional.")]
		[SerializeField] Stat shipSpeed;
		[Tooltip("How far below the body to look for what a teleport landed on.")]
		[SerializeField] float groundReach = 1.5f;
		[Tooltip("The ship's own rowboat, put on its deck at the start. Empty = none.")]
		[SerializeField] RowAshore boat;
		[Tooltip("The spot on deck the rowboat's hull rests on, in the ship's own space.")]
		[SerializeField] Vector3 boatPosition = new Vector3(-1.6f, 5.8f, -12.5f);
		[SerializeField] float boatYaw = 90f;
		[Tooltip("How close dry land must be to the ship for its rowboat to take you there.")]
		[SerializeField] float rowReach = 120f;

		public Transform Ship => ship;
		public bool CanBoard => ship != null && helmStation != null;

		// While set, the ship's rowboat is put away and can't take you ashore (e.g. while the ship sails itself to port).
		public bool BoatLocked {
			get => boatLocked;
			set {
				boatLocked = value;
				if (stowedBoat != null) stowedBoat.gameObject.SetActive(!value);
			}
		}

		public bool Aboard {
			get {
				XROrigin origin = PlayerRig.Origin;
				return ship != null && origin != null && origin.transform.IsChildOf(ship);
			}
		}

		private readonly RaycastHit[] hits = new RaycastHit[16];
		private TeleportationProvider provider;
		private float nextProviderSearch;
		// what the rig hangs under while riding: wherever it started on the ship, else the ship itself
		private Transform rideParent;
		private bool checkLanding;
		private bool boatLocked;
		private RowAshore stowedBoat;

		void OnEnable() {
			Active = this;
			ExplorationEvents.IslandEntered += HandleIslandEntered;
		}

		void OnDisable() {
			if (Active == this) Active = null;
			ExplorationEvents.IslandEntered -= HandleIslandEntered;
			if (provider != null) provider.locomotionEnded -= HandleTeleported;
			provider = null;
		}

		void Start() {
			if (ship == null) return;
			XROrigin origin = PlayerRig.Origin;
			Transform parent = origin != null ? origin.transform.parent : null;
			rideParent = parent != null && parent.IsChildOf(ship) ? parent : ship;
			if (boat != null) StowBoat();
		}

		// on deck, riding along, at the prefab's own size whatever the ship's scale
		private void StowBoat() {
			RowAshore stowed = Instantiate(boat, ship);
			stowedBoat = stowed;
			stowed.name = boat.name;
			if (boatLocked) stowed.gameObject.SetActive(false);
			Transform t = stowed.transform;
			t.localPosition = boatPosition;
			t.localRotation = Quaternion.Euler(0f, boatYaw, 0f);
			Vector3 shipScale = ship.lossyScale;
			Vector3 size = boat.transform.localScale;
			t.localScale = new Vector3(size.x / shipScale.x, size.y / shipScale.y, size.z / shipScale.z);
			// the hull's lowest point on the spot, wherever the model's pivot is
			Renderer[] parts = stowed.GetComponentsInChildren<Renderer>();
			if (parts.Length == 0) return;
			float bottom = float.MaxValue;
			foreach (Renderer part in parts) bottom = Mathf.Min(bottom, part.bounds.min.y);
			t.position += Vector3.up * (t.position.y - bottom);
		}

		void Update() {
			if (ship == null) return;
			HookTeleport();
			if (!checkLanding) return;
			checkLanding = false;
			CheckLanding();
		}

		// Stand at the helm, facing the wheel, and ride the ship again. Steering is still the helm's own trigger pull.
		public bool Board() {
			if (!CanBoard || !PlayerRig.TeleportTo(helmStation.position, helmStation.rotation)) return false;
			// XRI's teleport lands next frame and says so; this also covers a rig without one
			checkLanding = true;
			return true;
		}

		// Go ashore at the landing of the island whose dry land is nearest the ship, if any is within rowReach.
		// Landing there steps you off the ship like any teleport ashore.
		public bool RowAshore() {
			if (boatLocked) return false;
			IslandRoot island = IslandInReach();
			if (island == null || !PlayerRig.TeleportTo(island)) return false;
			checkLanding = true;
			return true;
		}

		// the island with dry land (high enough to stand on) nearest the ship, within rowReach of it
		public IslandRoot IslandInReach() {
			if (ship == null) return null;
			Vector3 from = ship.position;
			IslandRoot best = null;
			float bestDist = rowReach;
			foreach (IslandRoot island in IslandRoot.All) {
				if (island == null || island.Ground == null || island.Landing == null) continue;
				Bounds b = island.Ground.bounds;
				Vector3 flat = new Vector3(from.x, b.center.y, from.z);
				if ((b.ClosestPoint(flat) - flat).magnitude >= bestDist) continue;
				float dist = NearestDryLand(island, from, bestDist);
				if (dist < bestDist) {
					bestDist = dist;
					best = island;
				}
			}
			return best;
		}

		// rings out from the ship every 5 m: how far the first dry ground of this island is (max if none)
		private static float NearestDryLand(IslandRoot island, Vector3 from, float max) {
			const float Step = 5f;
			// as high above the sea as DryLandTeleportArea lets you teleport
			const float DryHeight = 0.15f;
			float dry = island.SeaLevel + DryHeight;
			float top = island.Ground.bounds.max.y + 1f;
			for (float r = 0f; r < max; r += Step) {
				int count = r < Step ? 1 : Mathf.CeilToInt(2f * Mathf.PI * r / Step);
				for (int i = 0; i < count; i++) {
					float a = i * 2f * Mathf.PI / count;
					Vector3 p = new Vector3(from.x + Mathf.Cos(a) * r, top, from.z + Mathf.Sin(a) * r);
					if (island.Ground.Raycast(new Ray(p, Vector3.down), out RaycastHit hit, top - dry + 1f) && hit.point.y >= dry) return r;
				}
			}
			return max;
		}

		private void HookTeleport() {
			if (provider != null || Time.time < nextProviderSearch) return;
			nextProviderSearch = Time.time + 1f;
			XROrigin origin = PlayerRig.Origin;
			provider = origin != null ? origin.GetComponentInChildren<TeleportationProvider>() : null;
			if (provider == null) provider = FindAnyObjectByType<TeleportationProvider>();
			if (provider != null) provider.locomotionEnded += HandleTeleported;
		}

		private void HandleTeleported(LocomotionProvider _) {
			checkLanding = true;
		}

		// the island noticed you before a teleport did (you got there some other way): step off all the same
		private void HandleIslandEntered(GameObject island) {
			XROrigin origin = PlayerRig.Origin;
			if (ship != null && origin != null && origin.transform.IsChildOf(ship)) GoAshore(origin.transform);
		}

		private void CheckLanding() {
			XROrigin origin = PlayerRig.Origin;
			if (origin == null) return;
			Transform rig = origin.transform;
			Physics.SyncTransforms();
			Collider under = GroundUnder(origin, PlayerRig.Body);
			if (under == null) return;
			bool aboard = rig.IsChildOf(ship);
			if (under.GetComponentInParent<IslandRoot>() != null) {
				if (aboard) GoAshore(rig);
			} else if (!aboard && under.transform.IsChildOf(ship)) {
				rig.SetParent(rideParent != null ? rideParent : ship, true);
				Physics.SyncTransforms();
			}
		}

		private void GoAshore(Transform rig) {
			rig.SetParent(null, true);
			Physics.SyncTransforms();
			if (shipSpeed != null) shipSpeed.SetValue(0f);
			if (autopilot != null) autopilot.CancelAutopilot();
		}

		// the nearest solid thing under the player's feet, skipping the rig itself and the gear it carries
		private Collider GroundUnder(XROrigin origin, CharacterController body) {
			Vector3 from;
			float reach;
			if (body != null && body.enabled) {
				from = body.bounds.center;
				reach = body.bounds.extents.y + groundReach;
			} else {
				from = origin.Camera != null ? origin.Camera.transform.position : origin.transform.position + Vector3.up;
				reach = Mathf.Max(0f, from.y - origin.transform.position.y) + groundReach;
			}
			int count = Physics.RaycastNonAlloc(from, Vector3.down, hits, reach, ~0, QueryTriggerInteraction.Ignore);
			Collider nearest = null;
			float nearestDist = float.MaxValue;
			for (int i = 0; i < count; i++) {
				Collider c = hits[i].collider;
				if (c == null || c.transform.IsChildOf(origin.transform) || c.GetComponentInParent<Gear>() != null) continue;
				if (hits[i].distance < nearestDist) {
					nearestDist = hits[i].distance;
					nearest = c;
				}
			}
			return nearest;
		}
	}
}
