using Alyssa;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Rishi {
	// Alyssa's panel over something you can grab, shown while a hand or ray points at it. It takes the place of a
	// first-visit popup standing in the same spot, and stays a moment after the pointer leaves so a ray wavering on
	// an edge doesn't flicker it. The script that does the grabbing says when it applies (ShowIf).
	[RequireComponent(typeof(XRBaseInteractable))]
	public class HoverTip : MonoBehaviour {

		[SerializeField] string title = "";
		[SerializeField] string text = "";
		[SerializeField] Vector3 offset = new Vector3(0f, 1.5f, 0f);
		[Tooltip("How long it stays after the pointer leaves.")]
		[SerializeField] float linger = 0.3f;

		// null = always
		public System.Func<bool> ShowIf;

		private XRBaseInteractable interactable;
		private TutorialPanel panel;
		private float hideAt = float.PositiveInfinity;

		void Awake() {
			interactable = GetComponent<XRBaseInteractable>();
		}

		void OnEnable() {
			interactable.firstHoverEntered.AddListener(OnHoverEntered);
			interactable.lastHoverExited.AddListener(OnHoverExited);
		}

		void OnDisable() {
			interactable.firstHoverEntered.RemoveListener(OnHoverEntered);
			interactable.lastHoverExited.RemoveListener(OnHoverExited);
			Hide(true);
		}

		void Update() {
			if (panel != null && Time.time >= hideAt) Hide(false);
		}

		public void Hide(bool instant) {
			hideAt = float.PositiveInfinity;
			if (panel != null) panel.Dismiss(instant);
			panel = null;
		}

		private void OnHoverEntered(HoverEnterEventArgs args) {
			hideAt = float.PositiveInfinity;
			if (panel != null || (ShowIf != null && !ShowIf())) return;
			Vector3 at = transform.position + offset;
			foreach (TutorialPanel open in FindObjectsByType<TutorialPanel>()) {
				// she stands each panel half its height above its anchor
				Vector3 d = open.transform.position - at;
				if (d.x * d.x + d.z * d.z < 0.04f && d.y > -0.1f && d.y < 1.5f) open.Dismiss(true);
			}
			panel = IslandText.Tip(title, text, transform, offset, 0f);
		}

		private void OnHoverExited(HoverExitEventArgs args) {
			hideAt = Time.time + linger;
		}
	}
}
