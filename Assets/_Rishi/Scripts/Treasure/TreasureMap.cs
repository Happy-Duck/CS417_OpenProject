using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Rishi {
	// A grabbable treasure map: a top-down sketch of the island it belongs to, with the red X drawn in
	// invisible ink. Hold it flat and the X is gone; tilt it toward the edge and the X shows.
	public class TreasureMap : MonoBehaviour {

		[SerializeField] Renderer paper;
		[SerializeField] Renderer ink;
		[SerializeField] float paperSize = 0.34f;
		[SerializeField] int resolution = 256;
		[SerializeField] Color parchment = new Color(0.95f, 0.84f, 0.62f);
		[Tooltip("Plays when a hand picks the map up.")]
		[SerializeField] AudioClip grabSound;

		public IslandRoot Island { get; private set; }
		public Vector3 TreasurePoint { get; private set; }

		// made for this map only, so they go when the map does
		private Texture2D snapshot;
		private Material paperMaterial;
		private XRGrabInteractable grab;

		void Awake() {
			grab = GetComponent<XRGrabInteractable>();
		}

		void OnEnable() {
			if (grab != null) grab.selectEntered.AddListener(OnGrabbed);
		}

		void OnDisable() {
			if (grab != null) grab.selectEntered.RemoveListener(OnGrabbed);
		}

		private void OnGrabbed(SelectEnterEventArgs args) {
			if (grabSound != null) Sfx.Play(grabSound, transform.position, 0.8f);
		}

		public void SetParts(Renderer paperRenderer, Renderer inkRenderer) {
			paper = paperRenderer;
			ink = inkRenderer;
		}

		public void Bind(IslandRoot island, Vector3 treasurePoint) {
			Island = island;
			TreasurePoint = treasurePoint;
			Bounds b = island.Ground.bounds;
			float half = Mathf.Max(b.extents.x, b.extents.z) * 1.15f;
			Vector3 center = new Vector3(b.center.x, island.SeaLevel, b.center.z);
			if (snapshot != null) Destroy(snapshot);
			snapshot = Snapshot(center, half, island.SeaLevel + 40f);
			paperMaterial = paper.material;
			paperMaterial.mainTexture = snapshot;
			paperMaterial.color = parchment;
			// map is "north up": world +Z is the top of the paper
			float u = (treasurePoint.x - center.x) / (half * 2f);
			float v = (treasurePoint.z - center.z) / (half * 2f);
			ink.transform.localPosition = new Vector3(u * paperSize, ink.transform.localPosition.y, v * paperSize);
		}

		void OnDestroy() {
			if (snapshot != null) Destroy(snapshot);
			if (paperMaterial != null) Destroy(paperMaterial);
		}

		// top-down picture of the island
		private Texture2D Snapshot(Vector3 center, float halfSize, float height) {
			GameObject camObj = new GameObject("Map Camera");
			Camera cam = camObj.AddComponent<Camera>();
			cam.enabled = false;
			cam.orthographic = true;
			cam.orthographicSize = halfSize;
			cam.transform.SetPositionAndRotation(new Vector3(center.x, height, center.z), Quaternion.Euler(90f, 0f, 0f));
			cam.nearClipPlane = 1f;
			cam.farClipPlane = 80f;
			cam.clearFlags = CameraClearFlags.SolidColor;
			cam.backgroundColor = new Color(0.45f, 0.62f, 0.72f);
			RenderTexture rt = RenderTexture.GetTemporary(resolution, resolution, 24);
			cam.targetTexture = rt;
			cam.Render();
			RenderTexture previous = RenderTexture.active;
			RenderTexture.active = rt;
			Texture2D tex = new Texture2D(resolution, resolution, TextureFormat.RGB24, false);
			tex.ReadPixels(new Rect(0, 0, resolution, resolution), 0, 0);
			tex.Apply();
			RenderTexture.active = previous;
			cam.targetTexture = null;
			RenderTexture.ReleaseTemporary(rt);
			Destroy(camObj);
			return tex;
		}
	}
}
