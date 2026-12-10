using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Rishi {
	// A spyglass: a camera at the far end renders a zoomed view onto the lens at the eyepiece.
	// Pull the trigger while holding it to switch magnification. The camera only renders while held.
	[RequireComponent(typeof(XRGrabInteractable))]
	public class Spyglass : MonoBehaviour {

		[SerializeField] Camera lensCamera;
		[SerializeField] Renderer lens;
		[SerializeField] float[] zoomFov = { 12f, 5f };
		[SerializeField] int resolution = 512;
		[SerializeField] AudioClip zoomSound;

		private XRGrabInteractable grab;
		private RenderTexture rt;
		private int zoomIndex;

		public float Fov => lensCamera != null ? lensCamera.fieldOfView : 0f;

		public void SetParts(Camera cam, Renderer lensRenderer, AudioClip click) {
			lensCamera = cam;
			lens = lensRenderer;
			zoomSound = click;
		}

		void Awake() {
			grab = GetComponent<XRGrabInteractable>();
			rt = new RenderTexture(resolution, resolution, 24);
			rt.name = "Spyglass View";
			lensCamera.targetTexture = rt;
			lensCamera.fieldOfView = zoomFov[0];
			lensCamera.enabled = false;
			lens.material.mainTexture = rt;
			lens.material.SetTexture("_BaseMap", rt);
		}

		void OnEnable() {
			grab.selectEntered.AddListener(OnGrabbed);
			grab.selectExited.AddListener(OnReleased);
			grab.activated.AddListener(OnActivated);
		}

		void OnDisable() {
			grab.selectEntered.RemoveListener(OnGrabbed);
			grab.selectExited.RemoveListener(OnReleased);
			grab.activated.RemoveListener(OnActivated);
		}

		void OnDestroy() {
			if (rt != null) rt.Release();
		}

		private void OnGrabbed(SelectEnterEventArgs args) {
			// sitting in its belt socket counts as a select too; only render in a hand
			if (args.interactorObject is GearSocket) return;
			SetViewing(true);
		}

		private void OnReleased(SelectExitEventArgs args) {
			if (args.interactorObject is GearSocket) return;
			SetViewing(false);
		}

		private void OnActivated(ActivateEventArgs args) {
			CycleZoom();
			Haptics.Pulse(args.interactorObject, Haptics.Tick, 0.03f);
		}

		public void SetViewing(bool viewing) {
			lensCamera.enabled = viewing;
		}

		public void CycleZoom() {
			zoomIndex = (zoomIndex + 1) % zoomFov.Length;
			lensCamera.fieldOfView = zoomFov[zoomIndex];
			if (zoomSound != null) Sfx.Play(zoomSound, transform.position, 0.5f);
			IslandText.Tag(Mathf.RoundToInt(60f / zoomFov[zoomIndex]) + "x", transform, Vector3.up * 0.15f, 1f);
		}
	}
}
