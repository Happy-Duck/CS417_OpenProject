using System.Collections;
using System.Collections.Generic;
using Alyssa;
using UnityEngine;

namespace Rishi {
	// A card that floats up in front of the player: unlock reveals ("New waters charted!") and achievement toasts.
	// It's one of Alyssa's panels with the title in the card's accent colour. Cards queue up so two never overlap.
	public class RevealCard : MonoBehaviour {

		private struct Card {
			public string title;
			public string body;
			public Color accent;
			public AudioClip sound;
			public float seconds;
		}

		private static RevealCard runner;
		private static readonly Queue<Card> queue = new Queue<Card>();
		private bool showing;

		public static readonly Color Unlock = IslandText.Accent;
		public static readonly Color Achievement = new Color(0.55f, 0.9f, 1f);

		// the size her own lesson panels use (Dylan's ship lessons, the kitchen), 1.4 m ahead
		const float Size = 0.008f;
		const float Ahead = 1.4f;
		// her panel grows up from its anchor, so the anchor sits low enough to centre a long card just below eye line
		const float Below = 0.32f;
		const int CharsPerLine = 40;

		public static bool Busy => runner != null && (runner.showing || queue.Count > 0);

		public static void Show(string title, string body, Color accent, AudioClip sound, float seconds = 6f) {
			if (runner == null) runner = new GameObject("Reveal Cards").AddComponent<RevealCard>();
			queue.Enqueue(new Card { title = title, body = body, accent = accent, sound = sound, seconds = seconds });
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() {
			runner = null;
			queue.Clear();
		}

		void Update() {
			if (!showing && queue.Count > 0) StartCoroutine(Present(queue.Dequeue()));
		}

		private IEnumerator Present(Card card) {
			showing = true;
			Camera cam = Camera.main;
			if (cam == null) { showing = false; yield break; }

			TutorialPanel.PanelStyle style = new TutorialPanel.PanelStyle();
			style.accent = card.accent;
			style.maxCharsPerLine = CharsPerLine;
			// this object is the anchor the panel follows; it floats lazily in front of the player's face
			transform.position = InFront(cam);
			TutorialPanel panel = TutorialPanel.Create(card.title, new[] { card.body }, transform, Vector3.zero, false, card.seconds, Size, style, null);
			if (card.sound != null) Sfx.Play(card.sound, cam.transform.position, 0.8f, 0f);

			// the panel closes itself after card.seconds, shrinks away, and is gone
			while (panel != null && cam != null) {
				transform.position = Vector3.Lerp(transform.position, InFront(cam), Time.deltaTime * 3f);
				yield return null;
			}
			showing = false;
		}

		private static Vector3 InFront(Camera cam) {
			Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
			return cam.transform.position + forward * Ahead - Vector3.up * Below;
		}
	}
}
