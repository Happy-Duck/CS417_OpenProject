using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Rishi {
	// One place to find the player's XR rig and its body (the CharacterController that walks), and to put
	// the player ashore. Works in MainScene too, where the rig rides along as a child of the ship.
	public static class PlayerRig {

		// a scene without a rig would otherwise search every object on every call, so a miss waits a second
		private const float RetryInterval = 1f;

		private static XROrigin origin;
		private static CharacterController body;
		private static float nextSearch;

		public static XROrigin Origin {
			get {
				if (origin == null && Time.realtimeSinceStartup >= nextSearch) {
					origin = Object.FindAnyObjectByType<XROrigin>();
					body = origin != null ? origin.GetComponentInChildren<CharacterController>() : null;
					nextSearch = Time.realtimeSinceStartup + RetryInterval;
				}
				return origin;
			}
		}

		public static CharacterController Body {
			get {
				return Origin != null ? body : null;
			}
		}

		// stand the player on an island's landing, facing inland (through XRI's teleport when there is one,
		// so it goes through the body properly)
		public static bool TeleportTo(IslandRoot island) {
			if (island == null || island.Landing == null) return false;
			return TeleportTo(island.Landing.position, island.Landing.rotation);
		}

		// feet at the spot, facing the way it faces
		public static bool TeleportTo(Vector3 position, Quaternion rotation) {
			TeleportationProvider provider = Object.FindAnyObjectByType<TeleportationProvider>();
			if (provider != null) {
				return provider.QueueTeleportRequest(new TeleportRequest {
					destinationPosition = position,
					destinationRotation = rotation,
					matchOrientation = MatchOrientation.TargetUpAndForward,
				});
			}
			if (Origin == null) return false;
			origin.transform.SetPositionAndRotation(position, rotation);
			Physics.SyncTransforms();
			return true;
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() {
			origin = null;
			body = null;
			nextSearch = 0f;
		}
	}
}
