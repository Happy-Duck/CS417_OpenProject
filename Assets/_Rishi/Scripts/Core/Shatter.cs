using UnityEngine;
using UnityEngine.Events;

namespace Rishi {
	// Replaces this prop with smaller harvestable pieces (staves, bottles, coconuts...).
	// Hook Break() to a StatReaction on Durability.
	[RequireComponent(typeof(LootDropper))]
	public class Shatter : MonoBehaviour {

		[Tooltip("Optional leftover model, e.g. a broken barrel.")]
		[SerializeField] GameObject brokenPrefab;
		[SerializeField] GameObject burstEffect;
		[SerializeField] AudioClip breakSound;
		[SerializeField] float brokenLifetime = 20f;

		public UnityEvent onBroken = new UnityEvent();

		private bool broken = false;

		public void SetVisuals(GameObject broken, GameObject effect, AudioClip sound) {
			brokenPrefab = broken;
			burstEffect = effect;
			breakSound = sound;
		}

		public void Break() {
			if (broken) return;
			broken = true;

			Vector3 pos = transform.position;
			foreach (Collider col in GetComponentsInChildren<Collider>()) col.enabled = false;
			foreach (Renderer rend in GetComponentsInChildren<Renderer>()) rend.enabled = false;

			if (brokenPrefab != null) {
				GameObject leftover = Instantiate(brokenPrefab, pos, transform.rotation);
				Destroy(leftover, brokenLifetime);
			}
			if (burstEffect != null) Destroy(Instantiate(burstEffect, pos + Vector3.up * 0.5f, Quaternion.identity), 4f);
			if (breakSound != null) Sfx.Play(breakSound, pos);

			GetComponent<LootDropper>().Drop();
			ExplorationEvents.RaiseBroken(gameObject);
			onBroken.Invoke();
			Destroy(gameObject, 0.1f);
		}
	}
}
