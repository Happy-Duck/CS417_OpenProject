using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Rishi {
	// The rowboat beached where you came ashore: grab it (up close or with the ray) to row back to your ship,
	// standing at the helm. Its HoverTip says so while you're ashore.
	[RequireComponent(typeof(XRSimpleInteractable))]
	public class RowBack : MonoBehaviour {

		private XRSimpleInteractable interactable;
		private HoverTip tip;

		void Awake() {
			interactable = GetComponent<XRSimpleInteractable>();
			tip = GetComponent<HoverTip>();
			if (tip != null) tip.ShowIf = () => ShipLink.Active != null && ShipLink.Active.CanBoard && !ShipLink.Active.Aboard;
		}

		void OnEnable() {
			interactable.selectEntered.AddListener(OnSelected);
		}

		void OnDisable() {
			interactable.selectEntered.RemoveListener(OnSelected);
		}

		private void OnSelected(SelectEnterEventArgs args) {
			ShipLink link = ShipLink.Active;
			if (link == null || link.Aboard || !link.Board()) return;
			if (tip != null) tip.Hide(true);
			Haptics.Pulse(args.interactorObject, Haptics.Firm, 0.12f);
		}
	}
}
