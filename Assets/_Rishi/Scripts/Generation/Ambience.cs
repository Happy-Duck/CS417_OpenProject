using UnityEngine;

namespace Rishi {
	// The sea and the wind, always on: two looping 2D sounds. The waves are full at sea and on the beach and fade
	// as you walk inland (quiet by inlandFade metres from the nearest water); the breeze picks up a little ashore.
	// It lives on the drop-in prefab rather than the ocean, so MainScene's audio only changes once the islands are in.
	public class Ambience : MonoBehaviour {

		[SerializeField] AudioClip waves;
		[SerializeField] AudioClip breeze;
		[SerializeField] float wavesAtSea = 0.6f;
		[Tooltip("Waves volume once you're inlandFade metres or more from the water.")]
		[SerializeField] float wavesInland = 0.15f;
		[SerializeField] float inlandFade = 60f;
		[SerializeField] float breezeAtSea = 0.1f;
		[SerializeField] float breezeAshore = 0.2f;
		[Tooltip("Seconds to ease from one volume to the next.")]
		[SerializeField] float easeSeconds = 1f;

		// where to look for water around the player, nearest first (8 directions each)
		static readonly float[] Rings = { 6f, 15f, 30f, 45f, 60f };
		const float SampleEvery = 0.5f;

		private AudioSource waveSource;
		private AudioSource breezeSource;
		private float wavesTarget;
		private float breezeTarget;
		private float nextSample;

		public bool Ashore { get; private set; }
		// metres to the nearest water (0 at sea or wading)
		public float Inland { get; private set; }
		public float WavesVolume => waveSource != null ? waveSource.volume : 0f;
		public float BreezeVolume => breezeSource != null ? breezeSource.volume : 0f;

		void Start() {
			waveSource = Loop("Waves", waves);
			breezeSource = Loop("Breeze", breeze);
			Sample();
		}

		private AudioSource Loop(string label, AudioClip clip) {
			if (clip == null) return null;
			GameObject obj = new GameObject(label);
			obj.transform.SetParent(transform, false);
			AudioSource source = obj.AddComponent<AudioSource>();
			source.clip = clip;
			source.loop = true;
			source.playOnAwake = false;
			source.spatialBlend = 0f;
			source.priority = 32;   // never dropped for a busy moment of effects
			source.volume = 0f;     // fades in
			source.outputAudioMixerGroup = Sfx.Output;
			source.time = Random.Range(0f, clip.length);
			source.Play();
			return source;
		}

		void Update() {
			if (Time.time >= nextSample) {
				nextSample = Time.time + SampleEvery;
				Sample();
			}
			float step = Time.deltaTime / Mathf.Max(0.01f, easeSeconds);
			if (waveSource != null) waveSource.volume = Mathf.MoveTowards(waveSource.volume, wavesTarget, step);
			if (breezeSource != null) breezeSource.volume = Mathf.MoveTowards(breezeSource.volume, breezeTarget, step);
		}

		private void Sample() {
			Camera cam = Camera.main;
			if (cam == null) return;
			Ashore = false;
			foreach (IslandRoot island in IslandRoot.All) {
				if (island.PlayerOnIsland) {
					Ashore = true;
					break;
				}
			}
			Inland = Ashore ? WaterDistance(cam.transform.position) : 0f;
			wavesTarget = Ashore ? Mathf.Lerp(wavesAtSea, wavesInland, Inland / inlandFade) : wavesAtSea;
			breezeTarget = Ashore ? breezeAshore : breezeAtSea;
		}

		// the nearest ring that has water in it (no island ground there, or ground under the sea)
		private float WaterDistance(Vector3 p) {
			float sea = WaterLevel.Exists ? WaterLevel.Y : 0f;
			if (IsWater(p, sea)) return 0f;
			foreach (float r in Rings) {
				for (int i = 0; i < 8; i++) {
					if (IsWater(p + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * r, sea)) return r;
				}
			}
			return inlandFade;
		}

		private static bool IsWater(Vector3 p, float sea) {
			return !IslandRoot.SeabedAt(p, out float y) || y < sea;
		}
	}
}
