using UnityEngine;

namespace Rishi {
	// One named number on one object (a barrel's Durability, a villager's Health).
	// Shared.Stat is global; this one lives per instance.
	[System.Serializable]
	public class InstanceStat {
		public string statName;
		public float value;
		[Tooltip("Change per second (Euler integration). 0 = no passive change.")]
		public float rate;
		public float min = 0f;
		public float max = 100f;
		[Tooltip("Start at a random value between min and max, so copies of a prefab (palms ripening, hens laying) don't all tick in step.")]
		public bool randomStart;

		[System.NonSerialized] public bool wasAtMin;
		[System.NonSerialized] public bool wasAtMax;

		public InstanceStat() { }

		public InstanceStat(string statName, float value, float max, float rate = 0f) {
			this.statName = statName;
			this.value = value;
			this.max = max;
			this.rate = rate;
		}

		public void Tick(float dt) {
			value += rate * dt;
			Clamp();
		}

		public void Clamp() {
			value = Mathf.Clamp(value, min, max);
		}

		public float GetNormalized() {
			if (max <= min) return 0f;
			return (value - min) / (max - min);
		}

		public bool IsAtMin() {
			return value <= min;
		}

		public bool IsAtMax() {
			return value >= max;
		}
	}
}
