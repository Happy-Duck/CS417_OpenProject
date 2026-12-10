using System.Collections.Generic;
using System.Globalization;
using Alyssa;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Rishi {
	// A one-time tip the first time a piece of gear is picked up by a hand (not when it sits in its belt
	// socket), as one of Alyssa's panels that follows the item.
	[RequireComponent(typeof(XRGrabInteractable))]
	public class FirstGrabHint : MonoBehaviour {

		[SerializeField] string id = "";
		[Tooltip("Empty: taken from a \"Name: ...\" message, or else the object's name.")]
		[SerializeField] string title = "";
		[TextArea] [SerializeField] string message = "Do the thing.";
		[SerializeField] float seconds = 7f;
		[SerializeField] Vector3 offset = new Vector3(0f, 0.25f, 0f);

		private static readonly HashSet<string> seen = new HashSet<string>();
		private XRGrabInteractable grab;
		private TutorialPanel panel;

		public void Configure(string hintId, string text) {
			id = hintId;
			message = text;
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() {
			seen.Clear();
		}

		void Awake() {
			grab = GetComponent<XRGrabInteractable>();
			if (string.IsNullOrEmpty(id)) id = name;
		}

		void OnEnable() {
			grab.selectEntered.AddListener(OnGrabbed);
		}

		void OnDisable() {
			grab.selectEntered.RemoveListener(OnGrabbed);
			if (panel != null) panel.Dismiss(true);
			panel = null;
		}

		private void OnGrabbed(SelectEnterEventArgs args) {
			if (args.interactorObject is XRSocketInteractor || !seen.Add(id)) return;
			string head = title, body = message;
			// "Spyglass: hold the lens up..." reads as the title "Spyglass" over "Hold the lens up..."
			int colon = message.IndexOf(':');
			int newline = message.IndexOf('\n');
			if (string.IsNullOrEmpty(head) && colon > 0 && colon <= 30 && (newline < 0 || newline > colon)) {
				head = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(message.Substring(0, colon));
				body = message.Substring(colon + 1).TrimStart();
				if (body.Length > 0) body = char.ToUpperInvariant(body[0]) + body.Substring(1);
			}
			if (string.IsNullOrEmpty(head)) head = name.Replace("(Clone)", "").Trim();
			panel = IslandText.Tip(head, body, transform, offset, seconds);
		}
	}
}
