using UnityEngine;
using UnityEngine.Serialization;

namespace Rishi {
	// The sea. A dense grid of low-poly waves around the player plus a flat skirt out to the horizon,
	// re-centered on the player every frame (snapped to the grid so the waves don't swim), so the ocean
	// has no edge anywhere, including across the looping seam.
	// This object's height is sea level; HeightAt() gives the exact wave height the shader draws.
	[ExecuteAlways]
	public class OceanSurface : MonoBehaviour {

		public static OceanSurface Instance { get; private set; }

		[System.Serializable]
		public struct Wave {
			public float directionDegrees;
			public float wavelength;
			public float amplitude;
			[Tooltip("Multiplier on deep-water wave speed.")]
			public float speed;
		}

		[SerializeField] Material material;
		[SerializeField] float cellSize = 2f;
		[Tooltip("Half-size of the detailed wave grid around the player (m).")]
		[SerializeField] float innerRadius = 110f;
		[Tooltip("How far the flat skirt reaches (m).")]
		[SerializeField] float outerRadius = 3500f;
		[SerializeField] Wave[] waves = {
			new Wave { directionDegrees = 30f, wavelength = 22f, amplitude = 0.18f, speed = 1f },
			new Wave { directionDegrees = 75f, wavelength = 11f, amplitude = 0.09f, speed = 1f },
			new Wave { directionDegrees = -20f, wavelength = 6f, amplitude = 0.05f, speed = 1f },
		};
		[Tooltip("Waves fade out between these distances from the player (m), well inside the detailed grid.")]
		[SerializeField] Vector2 waveFade = new Vector2(70f, 100f);

		[Header("Atmosphere")]
		[Tooltip("Make sure the player's camera can see islands far away.")]
		[SerializeField] float minCameraFar = 2600f;
		[SerializeField] bool controlFog = true;
		[Tooltip("What the far sea and the fog fade into. With Match Sky on, this is read off the scene's skybox when play starts.")]
		[FormerlySerializedAs("fogColor")]
		[SerializeField] Color horizonColor = new Color(0.66f, 0.8f, 0.9f);
		[Tooltip("Sample the skybox just above the horizon at start, so fog and the far sea melt into whatever sky the scene uses.")]
		[SerializeField] bool matchSky = true;
		[SerializeField] Vector2 fogRange = new Vector2(450f, 2500f);

		private Transform meshTransform;
		private Material sampledSky;
		private static readonly int HorizonId = Shader.PropertyToID("_OceanHorizonColor");
		private static readonly int TimeId = Shader.PropertyToID("_OceanTime");
		private static readonly int CenterId = Shader.PropertyToID("_OceanCenter");
		private static readonly int FadeId = Shader.PropertyToID("_OceanFade");
		private static readonly int SpeedsId = Shader.PropertyToID("_OceanSpeeds");
		private static readonly int[] WaveIds = { Shader.PropertyToID("_OceanWave0"), Shader.PropertyToID("_OceanWave1"), Shader.PropertyToID("_OceanWave2") };

		public float SeaLevel => transform.position.y;
		public Color HorizonColor => horizonColor;
		public Vector3 Center => meshTransform != null ? meshTransform.position : transform.position;
		public float Time => Application.isPlaying ? UnityEngine.Time.time : (float)UnityEngine.Time.realtimeSinceStartupAsDouble;

		void OnEnable() {
			Instance = this;
			BuildMesh();
		}

		void OnDisable() {
			if (Instance == this) Instance = null;
		}

		void Start() {
			if (!Application.isPlaying) return;
			MatchSky();
			if (controlFog) {
				RenderSettings.fog = true;
				RenderSettings.fogMode = FogMode.Linear;
				RenderSettings.fogStartDistance = fogRange.x;
				RenderSettings.fogEndDistance = fogRange.y;
			}
		}

		// the sky can change during play (night swaps the skybox), so the far sea and fog follow it
		private void MatchSky() {
			sampledSky = RenderSettings.skybox;
			if (matchSky && SampleSkyHorizon(out Color sky)) horizonColor = sky;
			if (controlFog) RenderSettings.fogColor = horizonColor;
		}

		// Renders only the skybox once, from sea level, in four directions, and averages a band just above
		// the horizon. Any skybox works (procedural or cubemap), so each scene's sea matches its own sky.
		private bool SampleSkyHorizon(out Color color) {
			color = horizonColor;
			if (RenderSettings.skybox == null) return false;
			const int width = 32, height = 64;
			GameObject obj = new GameObject("Sky Sampler");
			Camera cam = obj.AddComponent<Camera>();
			cam.enabled = false;
			cam.clearFlags = CameraClearFlags.Skybox;
			cam.cullingMask = 0;
			cam.fieldOfView = 20f;
			cam.nearClipPlane = 0.1f;
			cam.farClipPlane = 10f;
			RenderTexture rt = RenderTexture.GetTemporary(width, height, 16);
			cam.targetTexture = rt;
			Texture2D read = new Texture2D(width, height, TextureFormat.RGBA32, false);
			RenderTexture previous = RenderTexture.active;
			Color sum = Color.clear;
			int count = 0;
			for (int i = 0; i < 4; i++) {
				obj.transform.SetPositionAndRotation(new Vector3(0f, SeaLevel + 2f, 0f), Quaternion.Euler(0f, i * 90f + 45f, 0f));
				cam.Render();
				RenderTexture.active = rt;
				read.ReadPixels(new Rect(0, 0, width, height), 0, 0);
				read.Apply();
				// 20 deg over 64 rows: rows 3 to 6 above the middle are about 1-2 deg above the horizon
				for (int y = height / 2 + 3; y <= height / 2 + 6; y++) {
					for (int x = 0; x < width; x++) {
						sum += read.GetPixel(x, y);
						count++;
					}
				}
			}
			RenderTexture.active = previous;
			cam.targetTexture = null;
			RenderTexture.ReleaseTemporary(rt);
			Destroy(read);
			Destroy(obj);
			if (count == 0) return false;
			color = sum / count;
			color.a = 1f;
			return true;
		}

		private void BuildMesh() {
			Transform existing = transform.Find("Ocean Mesh");
			if (existing == null) {
				GameObject obj = new GameObject("Ocean Mesh");
				obj.hideFlags = HideFlags.DontSave;
				obj.transform.SetParent(transform, false);
				obj.AddComponent<MeshFilter>();
				MeshRenderer r = obj.AddComponent<MeshRenderer>();
				r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
				r.receiveShadows = false;
				existing = obj.transform;
			}
			meshTransform = existing;
			meshTransform.GetComponent<MeshRenderer>().sharedMaterial = material;
			meshTransform.GetComponent<MeshFilter>().sharedMesh = OceanMesh.Build(cellSize, innerRadius, outerRadius);
		}

		void LateUpdate() {
			if (meshTransform == null) return;
			if (Application.isPlaying && matchSky && RenderSettings.skybox != sampledSky) MatchSky();
			Camera cam = Camera.main;
#if UNITY_EDITOR
			if (!Application.isPlaying && UnityEditor.SceneView.lastActiveSceneView != null) cam = UnityEditor.SceneView.lastActiveSceneView.camera;
#endif
			if (cam != null) {
				if (Application.isPlaying && cam.farClipPlane < minCameraFar) cam.farClipPlane = minCameraFar;
				Vector3 p = cam.transform.position;
				// snap to the grid so vertices stay put while the waves move through them
				float snap = cellSize * 2f;
				meshTransform.position = new Vector3(Mathf.Round(p.x / snap) * snap, SeaLevel, Mathf.Round(p.z / snap) * snap);
			}
			PushToShader();
		}

		private void PushToShader() {
			Shader.SetGlobalFloat(TimeId, Time);
			// globals skip the sRGB-to-linear step a material color gets, so convert here (or the far sea washes out)
			Shader.SetGlobalVector(HorizonId, QualitySettings.activeColorSpace == ColorSpace.Linear ? (Vector4)horizonColor.linear : (Vector4)horizonColor);
			Vector3 c = Center;
			Shader.SetGlobalVector(CenterId, new Vector4(c.x, c.y, c.z, waveFade.x));
			Shader.SetGlobalVector(FadeId, new Vector4(waveFade.y, 0f, 0f, 0f));
			Vector4 speeds = Vector4.zero;
			for (int i = 0; i < WaveIds.Length; i++) {
				Wave w = i < waves.Length ? waves[i] : default;
				float k = w.wavelength > 0.01f ? 2f * Mathf.PI / w.wavelength : 0f;
				float a = w.directionDegrees * Mathf.Deg2Rad;
				Shader.SetGlobalVector(WaveIds[i], new Vector4(Mathf.Cos(a), Mathf.Sin(a), k, w.amplitude));
				// deep water: speed grows with wavelength
				speeds[i] = Mathf.Sqrt(9.81f * k) * w.speed;
			}
			Shader.SetGlobalVector(SpeedsId, speeds);
		}

		// exactly what the shader draws (so driftwood bobs on the visible waves)
		public float HeightAt(Vector3 position) {
			float h = 0f;
			float t = Time;
			for (int i = 0; i < waves.Length && i < 3; i++) {
				Wave w = waves[i];
				if (w.wavelength <= 0.01f) continue;
				float k = 2f * Mathf.PI / w.wavelength;
				float a = w.directionDegrees * Mathf.Deg2Rad;
				float d = Mathf.Cos(a) * position.x + Mathf.Sin(a) * position.z;
				h += w.amplitude * Mathf.Sin(d * k + t * Mathf.Sqrt(9.81f * k) * w.speed);
			}
			Vector3 c = Center;
			float dist = new Vector2(position.x - c.x, position.z - c.z).magnitude;
			float fade = 1f - Mathf.Clamp01((dist - waveFade.x) / Mathf.Max(1f, waveFade.y - waveFade.x));
			return SeaLevel + h * fade;
		}
	}
}
