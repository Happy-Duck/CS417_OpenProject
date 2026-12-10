using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Rishi {
	// Teleport area on an island that refuses the underwater shelf around it,
	// so you can't teleport onto the seabed.
	public class DryLandTeleportArea : TeleportationArea {

		[SerializeField] float minHeightAboveSea = 0.15f;

		private float SeaLevel => WaterLevel.Exists ? WaterLevel.Y : transform.root.position.y;

		protected override bool GenerateTeleportRequest(IXRInteractor interactor, RaycastHit raycastHit, ref TeleportRequest teleportRequest) {
			if (raycastHit.collider != null && raycastHit.point.y < SeaLevel + minHeightAboveSea) return false;
			return base.GenerateTeleportRequest(interactor, raycastHit, ref teleportRequest);
		}

		public override bool IsSelectableBy(IXRSelectInteractor interactor) {
			// show the blocked reticle over water instead of a valid one
			if (interactor is XRRayInteractor ray && ray.TryGetCurrent3DRaycastHit(out RaycastHit hit)
				&& hit.collider != null && hit.point.y < SeaLevel + minHeightAboveSea) {
				return false;
			}
			return base.IsSelectableBy(interactor);
		}
	}
}
