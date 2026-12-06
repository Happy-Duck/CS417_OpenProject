using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Rishi {
	// A belt socket that only takes one kind of gear (the pistol's holster won't swallow the lantern,
	// and random loot never gets stuck in it).
	public class GearSocket : XRSocketInteractor {

		public string gearName = "Pistol";

		public override bool CanHover(IXRHoverInteractable interactable) {
			return base.CanHover(interactable) && IsMine(interactable);
		}

		public override bool CanSelect(IXRSelectInteractable interactable) {
			return base.CanSelect(interactable) && IsMine(interactable);
		}

		private bool IsMine(IXRInteractable interactable) {
			Gear gear = interactable.transform.GetComponent<Gear>();
			return gear != null && gear.gearName == gearName;
		}
	}
}
