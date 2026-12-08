using Shared;
using UnityEngine;

namespace Rishi {
	// "Reach N of something": a shared Stat (Islands Explored, Days Completed...) or Resource (Doubloon).
	// Used for unlock thresholds and achievements alike.
	[System.Serializable]
	public class MetricGoal {
		public string label = "Goal";
		public Stat stat;
		public Resource resource;
		public float target = 1f;

		public float Value => stat != null ? stat.Value : resource != null ? resource.Value : 0f;
		public bool Met => (stat != null || resource != null) && Value >= target;

		public string Progress => label + "  (" + Mathf.FloorToInt(Mathf.Min(Value, target)) + " / " + Mathf.FloorToInt(target) + ")";
	}
}
