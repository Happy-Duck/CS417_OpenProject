using UnityEngine;
using UnityEngine.Audio;

namespace Rishi {
	// One-shot 3D sound effects from a small pool of AudioSources (AudioSource.PlayClipAtPoint makes and
	// destroys a GameObject for every sound). A slight random pitch keeps repeated sounds (coins, hits,
	// footsteps of loot) from sounding machine-gunned. Everything goes through one place, so the sounds can
	// be routed to a mixer group (for audio sliders) by setting Output once.
	public static class Sfx {

		public const float DefaultJitter = 0.06f;
		const int PoolSize = 24;

		// optional: the team's SFX mixer group, once there is one
		public static AudioMixerGroup Output;

		private static AudioSource[] pool;
		private static Transform root;
		private static int next;

		// pitchJitter 0 for chimes and stingers that should always sound the same
		public static void Play(AudioClip clip, Vector3 position, float volume = 1f, float pitchJitter = DefaultJitter) {
			if (clip == null) return;
			Start(NextSource(false), clip, position, volume, pitchJitter);
		}

		// one of several clips at random (footsteps). onlyIfFree skips the sound when every voice is busy,
		// so a footstep never cuts off a death or a chime.
		public static void Play(AudioClip[] clips, Vector3 position, float volume = 1f, bool onlyIfFree = false) {
			if (clips == null || clips.Length == 0) return;
			AudioClip clip = clips[Random.Range(0, clips.Length)];
			if (clip == null) return;
			AudioSource source = NextSource(onlyIfFree);
			if (source != null) Start(source, clip, position, volume, DefaultJitter);
		}

		private static void Start(AudioSource source, AudioClip clip, Vector3 position, float volume, float pitchJitter) {
			source.transform.position = position;
			source.clip = clip;
			source.volume = volume;
			source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
			source.outputAudioMixerGroup = Output;
			source.Play();
		}

		// a free source if there is one, otherwise the oldest (or none, with onlyIfFree)
		private static AudioSource NextSource(bool onlyIfFree) {
			if (root == null) Build();
			for (int i = 0; i < PoolSize; i++) {
				int k = (next + i) % PoolSize;
				if (!pool[k].isPlaying) {
					next = (k + 1) % PoolSize;
					return pool[k];
				}
			}
			if (onlyIfFree) return null;
			AudioSource oldest = pool[next];
			next = (next + 1) % PoolSize;
			return oldest;
		}

		// same 3D settings PlayClipAtPoint uses
		private static void Build() {
			root = new GameObject("Sfx Pool").transform;
			pool = new AudioSource[PoolSize];
			for (int i = 0; i < PoolSize; i++) {
				GameObject obj = new GameObject("Sfx " + i);
				obj.transform.SetParent(root, false);
				AudioSource source = obj.AddComponent<AudioSource>();
				source.playOnAwake = false;
				source.spatialBlend = 1f;
				source.rolloffMode = AudioRolloffMode.Logarithmic;
				source.minDistance = 1f;
				source.maxDistance = 500f;
				pool[i] = source;
			}
			next = 0;
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() {
			root = null;
			pool = null;
			next = 0;
			Output = null;
		}
	}
}
