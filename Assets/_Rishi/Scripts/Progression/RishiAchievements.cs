using Shared;
using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	[System.Serializable]
	public class AchievementDef {
		public string name;
		[TextArea] public string description;
		public MetricGoal goal = new MetricGoal();
		[Tooltip("Optional special condition instead of the goal: BeanCounter")]
		public string special;
		[System.NonSerialized] public bool done;
	}

	// Exploration achievements. Conditions are checked continuously; when one clears it's reported to the
	// team's shared AchievementsManager and the trophy shelf, with a toast card.
	public class RishiAchievements : MonoBehaviour {

		public static RishiAchievements Instance { get; private set; }

		[SerializeField] List<AchievementDef> achievements = new List<AchievementDef>();
		[SerializeField] AudioClip sound;
		[SerializeField] float checkInterval = 0.5f;

		public event System.Action<string, string> Achieved;

		public IReadOnlyList<AchievementDef> All => achievements;

		private float nextCheck;

		public void Configure(List<AchievementDef> list, AudioClip clip) {
			achievements = list;
			sound = clip;
		}

		void Awake() {
			Instance = this;
			foreach (AchievementDef a in achievements) a.done = false;
		}

		void Update() {
			if (Time.time < nextCheck) return;
			nextCheck = Time.time + checkInterval;
			foreach (AchievementDef a in achievements) {
				if (!a.done && IsMet(a)) Complete(a);
			}
		}

		private bool IsMet(AchievementDef a) {
			if (a.special == "BeanCounter") return ExplorationTracker.Instance != null && ExplorationTracker.Instance.BeanCounter;
			return a.goal.Met;
		}

		public void Complete(AchievementDef a) {
			if (a.done) return;
			a.done = true;
			if (AchievementsManager.Instance != null) AchievementsManager.Instance.CompleteAchievement(a.name);
			Achieved?.Invoke(a.name, a.description);
			// a scene with the shared achievement toast (MainScene) already shows it; the card would be a second one
			bool toasted = AchievementsManager.Instance != null && AchievementsManager.Instance.TryGetAchievementByName(a.name, out _)
				&& FindAnyObjectByType<AchievementNotif>() != null;
			if (!toasted) RevealCard.Show("Achievement: " + a.name, a.description, RevealCard.Achievement, sound, 4.5f);
		}

		// debug / demo
		public void CompleteByName(string name) {
			foreach (AchievementDef a in achievements) if (a.name == name) Complete(a);
		}
	}
}
