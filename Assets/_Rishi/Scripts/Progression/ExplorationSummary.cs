using System;

namespace Rishi {
	// Read-only exploration progress for other screens, e.g. the end-of-day menu. Nothing here draws
	// anything: show it however your screen works. The day's numbers (Islands Explored, Treasures Found,
	// Animals Killed, Villagers Killed, Barrels Broken) are the shared Stats in __Shared/Stats/Exploration.
	public static class ExplorationSummary {

		// false in a scene without Rishi's exploration (then Charted and Total are 0 and NextGoal is null)
		public static bool Available => RishiProgression.Instance != null;

		// discoveries charted so far (thresholds cleared), out of Total
		public static int Charted => Available ? RishiProgression.Instance.Cleared : 0;
		public static int Total => Available ? RishiProgression.Instance.Total : 0;

		// the goal for the next discovery, e.g. "Explore 3 islands  (1 / 3)"; null once everything is charted
		public static string NextGoal {
			get {
				if (!Available) return null;
				Threshold next = RishiProgression.Instance.Next;
				return next != null ? next.goal.Progress : null;
			}
		}

		// raised when a discovery is charted and again once its content is released
		public static event Action Changed;

		internal static void RaiseChanged() {
			Changed?.Invoke();
		}

		[UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
		static void ResetStatics() {
			Changed = null;
		}
	}
}
