using UnityEngine;
using UnityEngine.Events;

namespace Rishi {
	// Fires an event when a stat hits a limit or crosses a threshold.
	// This is the glue that turns stats into death, shattering, timed spawning, regrowth, etc.
	public class StatReaction : MonoBehaviour {

		public enum When { ReachesMin, ReachesMax, RisesAbove, FallsBelow }

		[SerializeField] InstanceStats stats;
		[SerializeField] string statName = "Health";
		[SerializeField] When when = When.ReachesMin;
		[SerializeField] float threshold = 0f;
		[SerializeField] bool onlyOnce = false;
		[Tooltip("Set the stat back to Reset Value after firing (timed spawners loop this way).")]
		[SerializeField] bool resetAfter = false;
		[SerializeField] float resetValue = 0f;

		public UnityEvent onTriggered = new UnityEvent();

		private bool fired = false;

		public string StatName => statName;

		public void Configure(InstanceStats target, string stat, When condition, float limit = 0f, bool once = false) {
			// re-subscribe if we're already listening to something
			if (isActiveAndEnabled) OnDisable();
			stats = target;
			if (isActiveAndEnabled) OnEnable();
			statName = stat;
			when = condition;
			threshold = limit;
			onlyOnce = once;
		}

		public void SetReset(bool reset, float value) {
			resetAfter = reset;
			resetValue = value;
		}

		void Awake() {
			if (stats == null) stats = GetComponentInParent<InstanceStats>();
		}

		void OnEnable() {
			if (stats == null) return;
			stats.OnStatChanged += HandleChanged;
			stats.OnStatReachedMin += HandleMin;
			stats.OnStatReachedMax += HandleMax;
		}

		void OnDisable() {
			if (stats == null) return;
			stats.OnStatChanged -= HandleChanged;
			stats.OnStatReachedMin -= HandleMin;
			stats.OnStatReachedMax -= HandleMax;
		}

		private void HandleMin(string name) {
			if (when == When.ReachesMin && name == statName) Fire();
		}

		private void HandleMax(string name) {
			if (when == When.ReachesMax && name == statName) Fire();
		}

		private void HandleChanged(string name, float oldValue, float newValue) {
			if (name != statName) return;
			if (when == When.RisesAbove && oldValue < threshold && newValue >= threshold) Fire();
			if (when == When.FallsBelow && oldValue > threshold && newValue <= threshold) Fire();
		}

		private void Fire() {
			if (onlyOnce && fired) return;
			fired = true;
			onTriggered.Invoke();
			if (resetAfter && stats != null) stats.Set(statName, resetValue);
		}
	}
}
