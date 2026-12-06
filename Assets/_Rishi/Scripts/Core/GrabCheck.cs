using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Rishi {
	// Grab a prop to try something (shake a palm for coconuts, pry open a chest).
	// If the stat isn't there yet, the player gets a hint explaining why and what to do instead.
	[RequireComponent(typeof(XRSimpleInteractable))]
	public class GrabCheck : MonoBehaviour {

		[SerializeField] InstanceStats stats;
		[SerializeField] string statName = "Ripeness";
		[SerializeField] float minValue = 60f;
		[SerializeField] bool resetStatOnPass = true;
		[Tooltip("{0} is replaced with the stat's percent.")]
		[TextArea] [SerializeField] string failMessage = "Not ready yet ({0}%).";
		[SerializeField] float hintHeight = 1.8f;
		[Tooltip("Plays at the prop when the grab works, on top of whatever it does next (the crack of prying driftwood open).")]
		[SerializeField] AudioClip passSound;

		public UnityEvent onPassed = new UnityEvent();

		private XRSimpleInteractable interactable;

		public void Configure(InstanceStats target, string stat, float min, bool reset, string message, float height) {
			stats = target;
			statName = stat;
			minValue = min;
			resetStatOnPass = reset;
			failMessage = message;
			hintHeight = height;
		}

		void Awake() {
			interactable = GetComponent<XRSimpleInteractable>();
			if (stats == null) stats = GetComponent<InstanceStats>();
		}

		void OnEnable() {
			interactable.selectEntered.AddListener(OnSelected);
		}

		void OnDisable() {
			interactable.selectEntered.RemoveListener(OnSelected);
		}

		private void OnSelected(SelectEnterEventArgs args) {
			bool passed = Try();
			// a firm thunk when it works, a small tick when it doesn't (the hint explains why)
			Haptics.Pulse(args.interactorObject, passed ? Haptics.Firm : Haptics.Tick, passed ? 0.12f : 0.04f);
		}

		public bool Try() {
			if (stats != null && stats.Has(statName) && stats.Get(statName) >= minValue) {
				if (passSound != null) Sfx.Play(passSound, transform.position);
				onPassed.Invoke();
				if (resetStatOnPass) stats.Set(statName, stats.Find(statName).min);
				return true;
			}
			int pct = stats != null && stats.Has(statName) ? Mathf.RoundToInt(stats.GetNormalized(statName) * 100f) : 0;
			// kelp can stand 1.6 m deep: keep the hint above the water
			Vector3 at = transform.position + Vector3.up * hintHeight;
			if (WaterLevel.Exists) at.y = Mathf.Max(at.y, WaterLevel.Y + 0.4f);
			Hint.Show(name + "_" + statName, string.Format(failMessage, pct), at);
			return false;
		}
	}
}
