using Alyssa;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Rishi {
	// The rowboat beached where you came ashore: grab it (up close or with the ray) to row back to your ship,
	// standing at the helm. Pointing at it says so.
	[RequireComponent(typeof(XRSimpleInteractable))]
	public class RowBack : MonoBehaviour {

		[Tooltip("Shown while a hand or ray points at the boat.")]
		[SerializeField] string hoverTitle = "Rowboat";
		[SerializeField] string hoverText = "Grab it to row back to the ship.";
		[SerializeField] Vector3 hoverOffset = new Vector3(0f, 1.5f, 0f);
		[Tooltip("How long the text stays after the pointer leaves, so a ray wavering on the boat's edge doesn't flicker it.")]
		[SerializeField] float hoverLinger = 0.3f;

		private XRSimpleInteractable interactable;
		private TutorialPanel hoverPanel;
		private float hideAt = float.PositiveInfinity;

		void Awake() {
			interactable = GetComponent<XRSimpleInteractable>();
		}

		void OnEnable() {
			interactable.selectEntered.AddListener(OnSelected);
			interactable.firstHoverEntered.AddListener(OnHoverEntered);
			interactable.lastHoverExited.AddListener(OnHoverExited);
		}

		void OnDisable() {
			interactable.selectEntered.RemoveListener(OnSelected);
			interactable.firstHoverEntered.RemoveListener(OnHoverEntered);
			interactable.lastHoverExited.RemoveListener(OnHoverExited);
			HideHover(true);
		}

		private void OnSelected(SelectEnterEventArgs args) {
			ShipLink link = ShipLink.Active;
			if (link == null || link.Aboard || !link.Board()) return;
			HideHover(true);
			Haptics.Pulse(args.interactorObject, Haptics.Firm, 0.12f);
		}

		void Update() {
			if (hoverPanel != null && Time.time >= hideAt) HideHover(false);
		}

		private void OnHoverEntered(HoverEnterEventArgs args) {
			hideAt = float.PositiveInfinity;
			ShipLink link = ShipLink.Active;
			if (hoverPanel != null || link == null || !link.CanBoard || link.Aboard) return;
			// the first-visit popup says the same thing in the same spot: this one takes its place
			Vector3 at = transform.position + hoverOffset;
			foreach (TutorialPanel open in FindObjectsByType<TutorialPanel>()) {
				Vector3 d = open.transform.position - at;
				if (d.x * d.x + d.z * d.z < 0.04f && d.y > -0.1f && d.y < 1.5f) open.Dismiss(true);
			}
			hoverPanel = IslandText.Tip(hoverTitle, hoverText, transform, hoverOffset, 0f);
		}

		private void OnHoverExited(HoverExitEventArgs args) {
			hideAt = Time.time + hoverLinger;
		}

		private void HideHover(bool instant) {
			hideAt = float.PositiveInfinity;
			if (hoverPanel != null) hoverPanel.Dismiss(instant);
			hoverPanel = null;
		}
	}
}
