using UnityEngine;
using UnityEngine.Rendering;

namespace Rishi {
	// The visible cue over an NPC's head when a flag is thrown ("?" aware, "!" fleeing...). It stays a bare glyph
	// (one character in one of Alyssa's panels would sit at the end of a wide bar), but uses her panel font and pops
	// in and shrinks out the way her panels do. The colours come from the brains, mostly her accents.
	public class FlagIcon : MonoBehaviour {

		[SerializeField] float height = 2.2f;

		// her panels render text at 96 pt with Character Size scaled to match; this keeps the glyph's old size (0.035 at 80 pt)
		const int FontSize = 96;
		const float CharacterSize = 0.035f * 80f / FontSize;
		const float PopIn = 0.22f;
		const float ShrinkOut = 0.15f;

		private TextMesh text;
		private Transform cam;
		private bool showing;
		private float anim;   // 0 hidden .. 1 shown

		void Awake() {
			GameObject obj = new GameObject("Flag Icon");
			obj.transform.SetParent(transform, false);
			obj.transform.localPosition = Vector3.up * height;
			obj.transform.localScale = Vector3.zero;
			text = obj.AddComponent<TextMesh>();
			text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			text.anchor = TextAnchor.LowerCenter;
			text.alignment = TextAlignment.Center;
			text.fontSize = FontSize;
			text.characterSize = CharacterSize;
			text.fontStyle = FontStyle.Bold;
			text.text = "";
			MeshRenderer mr = obj.GetComponent<MeshRenderer>();
			if (text.font != null) mr.sharedMaterial = text.font.material;
			mr.shadowCastingMode = ShadowCastingMode.Off;
			mr.receiveShadows = false;
		}

		public void SetHeight(float h) {
			height = h;
			if (text != null) text.transform.localPosition = Vector3.up * height;
		}

		public void Show(string symbol, Color color) {
			if (showing && text.text == symbol && text.color == color) return;
			// a new flag pops in fresh, like a new panel of hers
			if (text.text != symbol || text.color != color) anim = 0f;
			text.text = symbol;
			text.color = color;
			showing = true;
		}

		public void Hide() {
			showing = false;
		}

		void LateUpdate() {
			if (!showing && anim <= 0f) return;
			anim = Mathf.MoveTowards(anim, showing ? 1f : 0f, Time.deltaTime / (showing ? PopIn : ShrinkOut));
			if (!showing && anim <= 0f) text.text = "";

			if (cam == null && Camera.main != null) cam = Camera.main.transform;
			if (cam != null) {
				// mostly upright, like her panels, instead of tilting back at the player
				Vector3 away = text.transform.position - cam.position;
				away.y *= 0.35f;
				if (away.sqrMagnitude > 0.0001f) text.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
			}
			float s = showing ? EaseOutBack(anim) : anim;
			text.transform.localScale = Vector3.one * s / Mathf.Max(0.01f, transform.lossyScale.x);
		}

		// the same overshoot as her panels' pop-in
		private static float EaseOutBack(float x) {
			const float c1 = 1.70158f;
			const float c3 = c1 + 1f;
			float p = x - 1f;
			return 1f + c3 * p * p * p + c1 * p * p;
		}
	}
}
