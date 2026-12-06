using UnityEngine;

namespace Rishi {
	// Fades a light out quickly (muzzle flash glow).
	[RequireComponent(typeof(Light))]
	public class FlashFade : MonoBehaviour {

		[SerializeField] float fadeTime = 0.12f;

		private Light flash;
		private float startIntensity;
		private float age;

		void Awake() {
			flash = GetComponent<Light>();
			startIntensity = flash.intensity;
		}

		void Update() {
			age += Time.deltaTime;
			flash.intensity = Mathf.Lerp(startIntensity, 0f, age / fadeTime);
			if (age >= fadeTime) flash.enabled = false;
		}
	}
}
