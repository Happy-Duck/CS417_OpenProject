using Alyssa;
using UnityEngine;

namespace Rishi {
	// Floating text on the islands, drawn with Alyssa's TutorialPanel (Assets/__Shared/Tutorial Scripts) so it looks
	// like the kitchen and ship lessons. Nothing here is modal. Short-lived text is sized from its distance to the
	// player, so a hint at the pistol's muzzle and one over a chest read at the same size.
	public class IslandText : MonoBehaviour {

		public static readonly Color Accent = new TutorialPanel.PanelStyle().accent;
		public static readonly Color WarningAccent = TutorialPanel.PanelStyle.Warning().accent;
		public static readonly Color TagAccent = TutorialPanel.PanelStyle.Tag().accent;

		// how tall one line of body text looks, in degrees
		const float BodyDegrees = 2.4f;
		const float TagDegrees = 2f;
		const float AnnounceDegrees = 2.8f;
		// in her panels one body line is characterSize x 6.4 m (a 96 pt font with Character Size scaled by 64/96)
		const float LinePerSize = 6.4f;

		// pickup pops: how long one stays, and how close together repeats merge into one ("+3 Rice")
		const float GainSeconds = 1.2f;
		const float MergeSeconds = 0.5f;
		const float MergeDistance = 1.5f;

		private static TutorialPanel warning;
		private static IslandText lastGain;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() {
			warning = null;
			lastGain = null;
		}

		// An IslandText object is the anchor a pickup pop rises on; it closes the pill when its time is up.
		private TutorialPanel panel;
		private TextMesh label;
		private string key;
		private float total, lastAt, closeAt, rise, age;
		private Vector3 start;

		// the characterSize that makes one body line look `degrees` tall from where the player is now
		public static float SizeAt(Vector3 at, float degrees) {
			Camera cam = Camera.main;
			float distance = cam != null ? Vector3.Distance(cam.transform.position, at) : 2f;
			return Mathf.Clamp(distance * Mathf.Tan(degrees * Mathf.Deg2Rad) / LinePerSize, 0.002f, 0.02f);
		}

		// Her orange warning, one at a time. "Headline\nAdvice" becomes the title and the body, like her hints.
		public static TutorialPanel Warn(string message, Vector3 at, float seconds = 3.5f) {
			return Warn(message, null, at, seconds);
		}

		// the same, riding along with `follow` (`offset` from it), so one on a sailing ship isn't left behind
		public static TutorialPanel Warn(string message, Transform follow, Vector3 offset, float seconds = 3.5f) {
			if (warning != null) warning.Dismiss(true);
			int cut = message.IndexOf('\n');
			string title = cut < 0 ? message : message.Substring(0, cut);
			string body = cut < 0 ? "" : message.Substring(cut + 1);
			Vector3 at = follow != null ? follow.position + offset : offset;
			warning = TutorialPanel.Create(title, new[] { body }, follow, offset, false, seconds, SizeAt(at, BodyDegrees), TutorialPanel.PanelStyle.Warning(), null);
			return warning;
		}

		// a tip with a title that follows an item
		public static TutorialPanel Tip(string title, string body, Transform follow, Vector3 offset, float seconds) {
			return TutorialPanel.Create(title, new[] { body }, follow, offset, false, seconds, SizeAt(follow.position + offset, BodyDegrees), new TutorialPanel.PanelStyle(), null);
		}

		// a spoken line over someone's head that follows them
		public static TutorialPanel Say(string line, Transform follow, Vector3 offset, float seconds) {
			return TutorialPanel.Create("", new[] { line }, follow, offset, false, seconds, SizeAt(follow.position + offset, BodyDegrees), new TutorialPanel.PanelStyle(), null);
		}

		// a short headline at a spot ("Buried treasure!")
		public static TutorialPanel Announce(string title, Vector3 at, float seconds) {
			return TutorialPanel.Create(title, null, null, at, false, seconds, SizeAt(at, AnnounceDegrees), new TutorialPanel.PanelStyle(), null);
		}

		// her green tag pill with a few words, following something ("12x")
		public static TutorialPanel Tag(string title, Transform follow, Vector3 offset, float seconds) {
			return TutorialPanel.Create(title, null, follow, offset, false, seconds, SizeAt(follow.position + offset, TagDegrees), TutorialPanel.PanelStyle.Tag(), null);
		}

		// a name tag that stays until dismissed (trophy names), at a fixed size; the text wraps at her tag's 20 characters
		public static TutorialPanel Label(string text, Transform follow, Vector3 offset, float size) {
			return TutorialPanel.Create("", new[] { text }, follow, offset, false, 0f, size, TutorialPanel.PanelStyle.Tag(), null);
		}

		// "+1 Rice" as her tag pill (orange when stolen) that rises a little. Grabbing the same thing again close by
		// within half a second counts up the same pill ("+3 Rice") instead of stacking another one.
		public static void Gain(string what, float amount, Vector3 at, bool stolen) {
			string key = what + (stolen ? " (stolen)" : "");
			IslandText g = lastGain;
			if (g != null && g.label != null && g.key == key && Time.time - g.lastAt < MergeSeconds && Vector3.Distance(g.start, at) < MergeDistance) {
				g.total += amount;
				g.label.text = GainText(g.total, what);
				g.lastAt = Time.time;
				g.closeAt = Time.time + GainSeconds;
				return;
			}
			TutorialPanel.PanelStyle style = TutorialPanel.PanelStyle.Tag();
			if (stolen) style.accent = WarningAccent;
			float size = SizeAt(at, TagDegrees);
			g = new GameObject("Gain Text").AddComponent<IslandText>();
			g.transform.position = at;
			g.start = at;
			g.key = key;
			g.total = amount;
			g.lastAt = Time.time;
			g.closeAt = Time.time + GainSeconds;
			g.rise = size * LinePerSize * 1.25f * 1.5f;   // about one and a half title lines
			g.panel = TutorialPanel.Create(GainText(amount, what), null, g.transform, Vector3.zero, false, 0f, size, style, null);
			// her panel has no way to change its text, so a merge edits the pill's title TextMesh (if it can't be found, pills just stack)
			foreach (TextMesh t in g.panel.GetComponentsInChildren<TextMesh>()) if (t.name == "Title") g.label = t;
			lastGain = g;
		}

		private static string GainText(float amount, string what) {
			return "+" + amount + " " + what;
		}

		void Update() {
			age += Time.deltaTime;
			transform.position = start + Vector3.up * rise * (1f - Mathf.Exp(-3f * age));
			if (Time.time < closeAt) return;
			if (panel != null) panel.Dismiss();
			if (lastGain == this) lastGain = null;
			Destroy(gameObject);
		}
	}
}
