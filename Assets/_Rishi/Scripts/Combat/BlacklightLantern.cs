using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Rishi {
	// A ghostly blacklight lantern. Pull the trigger while holding it to switch the beam on or off;
	// hidden blacklight writing (shipwreck hulls, the ship) only shows where the beam points.
	[RequireComponent(typeof(XRGrabInteractable))]
	public class BlacklightLantern : MonoBehaviour {

		private static readonly int PosId = Shader.PropertyToID("_BlacklightPos");
		private static readonly int DirId = Shader.PropertyToID("_BlacklightDir");

		[SerializeField] Transform beam;
		[SerializeField] Light beamLight;
		[SerializeField] AudioClip clickSound;
		[SerializeField] bool on = false;

		private XRGrabInteractable grab;

		public bool On => on;

		public void SetParts(Transform beamOrigin, Light spot, AudioClip click) {
			beam = beamOrigin;
			beamLight = spot;
			clickSound = click;
		}

		void Awake() {
			grab = GetComponent<XRGrabInteractable>();
			if (beam == null) beam = transform;
		}

		void OnEnable() {
			grab.activated.AddListener(OnActivated);
		}

		void OnDisable() {
			grab.activated.RemoveListener(OnActivated);
			Shader.SetGlobalVector(PosId, Vector4.zero);
		}

		private void OnActivated(ActivateEventArgs args) {
			Toggle();
			Haptics.Pulse(args.interactorObject, Haptics.Tick, 0.04f);
		}

		public void Toggle() {
			on = !on;
			if (clickSound != null) Sfx.Play(clickSound, transform.position, 0.6f);
		}

		void Update() {
			if (beamLight != null) beamLight.enabled = on;
			// w = 1 turns the ink on; the shader reads where the beam is and where it points
			Vector3 p = beam.position;
			Shader.SetGlobalVector(PosId, new Vector4(p.x, p.y, p.z, on ? 1f : 0f));
			Shader.SetGlobalVector(DirId, beam.forward);
		}
	}
}
