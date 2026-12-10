using UnityEngine;
using UnityEngine.Events;

namespace Rishi {
	// Anything a musket ball, thrown object or tool can damage.
	// Routes the hit into a stat (Health for creatures, Durability for props).
	public class Hittable : MonoBehaviour {

		[SerializeField] InstanceStats stats;
		[SerializeField] string statName = "Health";
		[SerializeField] float damageMultiplier = 1f;
		[SerializeField] AudioClip hitSound;
		[SerializeField] GameObject hitEffect;

		public UnityEvent onHit = new UnityEvent();

		public string StatName => statName;
		public bool IsDepleted => stats != null && stats.Has(statName) && stats.Get(statName) <= stats.Find(statName).min;

		public void Configure(InstanceStats target, string stat, float multiplier = 1f) {
			stats = target;
			statName = stat;
			damageMultiplier = multiplier;
		}

		void Awake() {
			if (stats == null) stats = GetComponent<InstanceStats>();
		}

		public void TakeHit(float damage, Vector3 point, Vector3 direction, GameObject source) {
			if (stats == null || IsDepleted) return;

			float amount = damage * damageMultiplier;
			if (hitSound != null) Sfx.Play(hitSound, point);
			if (hitEffect != null) Destroy(Instantiate(hitEffect, point, Quaternion.LookRotation(-direction)), 3f);

			ExplorationEvents.RaiseHit(gameObject, source, amount, point);
			onHit.Invoke();
			stats.Change(statName, -amount);
		}

		// for colliders on child objects (villager limbs, barrel staves)
		public static Hittable FindFrom(Collider col) {
			if (col == null) return null;
			return col.GetComponentInParent<Hittable>();
		}
	}
}
