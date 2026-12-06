using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.AI;

namespace Rishi {
	// The ocean loops: sail off one edge and you come back in on the opposite one.
	// The ship (and the player, if they're aboard) and floating debris are shifted by the loop size.
	// Islands are spaced around the loop (WorldGenerator.WrapDelta) so nothing overlaps at the seam.
	public class WorldWrap : MonoBehaviour {

		[Tooltip("The ship root(s). Anything near a wrapped ship (the player on deck) moves with it.")]
		[SerializeField] List<Transform> ships = new List<Transform>();
		[SerializeField] float carryRadius = 40f;
		[SerializeField] bool wrapPlayerAlone = true;

		public event System.Action<Transform, Vector3> Wrapped;

		private XROrigin player;

		public void AddShip(Transform ship) {
			if (ship != null && !ships.Contains(ship)) ships.Add(ship);
		}

		void LateUpdate() {
			WorldGenerator world = WorldGenerator.Instance;
			if (world == null || world.WrapSize.x <= 0f) return;
			if (player == null) player = FindAnyObjectByType<XROrigin>();

			foreach (Transform ship in ships) {
				if (ship == null) continue;
				Vector3 shift = ShiftFor(ship.position, world);
				if (shift == Vector3.zero) continue;
				// a rig parented to the ship (riding it, as in MainScene) already moves with it
				bool carry = player != null && !player.transform.IsChildOf(ship)
					&& Vector3.Distance(player.transform.position, ship.position) < carryRadius;
				Move(ship, shift);
				if (carry) Move(player.transform, shift);
			}
			// a rig riding a ship wraps with the ship, never on its own (it would be left a loop away from its deck)
			if (wrapPlayerAlone && player != null && !Riding(player.transform)) {
				Vector3 shift = ShiftFor(player.transform.position, world);
				if (shift != Vector3.zero) Move(player.transform, shift);
			}
			for (int i = Floater.All.Count - 1; i >= 0; i--) {
				Floater f = Floater.All[i];
				Vector3 shift = ShiftFor(f.transform.position, world);
				if (shift != Vector3.zero) Move(f.transform, shift);
			}
		}

		private bool Riding(Transform t) {
			foreach (Transform ship in ships) {
				if (ship != null && t.IsChildOf(ship)) return true;
			}
			return false;
		}

		private static Vector3 ShiftFor(Vector3 position, WorldGenerator world) {
			Vector3 d = position - world.Center;
			Vector2 half = world.WrapSize * 0.5f;
			Vector3 shift = Vector3.zero;
			if (d.x > half.x) shift.x = -world.WrapSize.x;
			else if (d.x < -half.x) shift.x = world.WrapSize.x;
			if (d.z > half.y) shift.z = -world.WrapSize.y;
			else if (d.z < -half.y) shift.z = world.WrapSize.y;
			return shift;
		}

		private void Move(Transform t, Vector3 shift) {
			NavMeshAgent agent = t.GetComponent<NavMeshAgent>();
			if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Warp(t.position + shift);
			else t.position += shift;
			Physics.SyncTransforms();
			Wrapped?.Invoke(t, shift);
		}
	}
}
