using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Rishi {
	// The ship's rowboat, stowed on deck: grab it (up close or with the ray) to row ashore to the nearest island,
	// landing beside that island's rowboat. Its HoverTip says so while you're aboard. With no land close enough it
	// says to sail closer.
	[RequireComponent(typeof(XRSimpleInteractable))]
	public class RowAshore : MonoBehaviour {

		[Tooltip("Shown when no island is close enough: the headline, then the way out.")]
		[SerializeField] string tooFar = "Too far from land\nSail closer to an island.";

		private XRSimpleInteractable interactable;
		private HoverTip tip;

		void Awake() {
			interactable = GetComponent<XRSimpleInteractable>();
			tip = GetComponent<HoverTip>();
			if (tip != null) tip.ShowIf = () => ShipLink.Active != null && ShipLink.Active.Aboard;
		}

		void OnEnable() {
			interactable.selectEntered.AddListener(OnSelected);
		}

		void OnDisable() {
			interactable.selectEntered.RemoveListener(OnSelected);
		}

		private void OnSelected(SelectEnterEventArgs args) {
			ShipLink link = ShipLink.Active;
			if (link == null || !link.Aboard) return;
			// the warning stands where the hover text was
			if (tip != null) tip.Hide(true);
			if (!link.RowAshore()) {
				Hint.Show("row_too_far", tooFar, transform.position + Vector3.up * 1.5f);
				Haptics.Pulse(args.interactorObject, Haptics.Light);
				return;
			}
			Haptics.Pulse(args.interactorObject, Haptics.Firm, 0.12f);
		}
	}
}
