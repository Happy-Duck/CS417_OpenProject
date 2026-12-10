using UnityEngine;

namespace Rishi {
	// A thud when it lands (a coconut falling out of a palm, or thrown). Softer bounces are quieter,
	// and a bounce right after a landing stays silent.
	public class LandSound : MonoBehaviour {

		[SerializeField] AudioClip clip;
		[Tooltip("Slower bumps (rolling, being set down) make no sound.")]
		[SerializeField] float minSpeed = 1.5f;
		[Tooltip("Volume at a hard landing (6 m/s or more); slower landings are quieter.")]
		[SerializeField] float volume = 0.8f;

		private float lastPlayed = -1f;

		void OnCollisionEnter(Collision collision) {
			float speed = collision.relativeVelocity.magnitude;
			if (clip == null || speed < minSpeed || Time.time - lastPlayed < 0.4f) return;
			lastPlayed = Time.time;
			Vector3 at = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
			Sfx.Play(clip, at, volume * Mathf.Clamp01(speed / 6f));
		}
	}
}
