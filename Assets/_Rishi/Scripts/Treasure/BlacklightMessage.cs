using UnityEngine;

namespace Rishi {
	// Writing that only shows inside the blacklight lantern's beam. Uses a TextMesh for the letters and
	// swaps its material for the invisible-ink shader in blacklight mode.
	[RequireComponent(typeof(TextMesh))]
	public class BlacklightMessage : MonoBehaviour {

		[SerializeField] Material blacklightInk;
		[TextArea] [SerializeField] string message = "Cap'n's stash lies under the palms";
		[Tooltip("Plays once when the lantern's beam first finds the writing, and again only after the beam has been away a moment.")]
		[SerializeField] AudioClip revealSound;
		[Tooltip("The chime only plays within this distance of the lantern (the ink itself shows at any distance).")]
		[SerializeField] float revealRange = 10f;

		static readonly int PosId = Shader.PropertyToID("_BlacklightPos");
		static readonly int DirId = Shader.PropertyToID("_BlacklightDir");
		static readonly int ConeId = Shader.PropertyToID("_BlacklightCone");
		const float RearmSeconds = 1.5f;

		private TextMesh text;
		private Material instance;
		private Renderer textRenderer;
		private bool revealed = false;
		private float lastLit = -100f;

		public void Configure(Material ink, string line) {
			blacklightInk = ink;
			message = line;
		}

		void Start() {
			text = GetComponent<TextMesh>();
			text.text = message;
			if (blacklightInk == null) return;
			instance = new Material(blacklightInk);
			ApplyFontTexture(text.font);
			textRenderer = GetComponent<MeshRenderer>();
			textRenderer.sharedMaterial = instance;
			Font.textureRebuilt += ApplyFontTexture;
		}

		// the same cone test as the ink shader (InvisibleInk), on the middle of the writing, plus a range
		void Update() {
			if (revealSound == null || instance == null) return;
			Vector4 lamp = Shader.GetGlobalVector(PosId);
			bool lit = false;
			if (lamp.w > 0.5f) {
				Vector3 toText = textRenderer.bounds.center - (Vector3)lamp;
				lit = toText.sqrMagnitude < revealRange * revealRange
					&& Vector3.Angle(Shader.GetGlobalVector(DirId), toText) < instance.GetFloat(ConeId);
			}
			if (lit) {
				lastLit = Time.time;
				if (!revealed) {
					revealed = true;
					Sfx.Play(revealSound, textRenderer.bounds.center, 0.8f, 0f);
				}
			} else if (revealed && Time.time - lastLit > RearmSeconds) {
				revealed = false;
			}
		}

		void OnDestroy() {
			Font.textureRebuilt -= ApplyFontTexture;
		}

		// dynamic fonts rebuild their atlas when new letters show up anywhere, so follow it
		private void ApplyFontTexture(Font font) {
			if (instance == null || text == null || font != text.font) return;
			instance.SetTexture("_BaseMap", font.material.mainTexture);
		}
	}
}
