using System.Collections.Generic;
using Alyssa;
using UnityEngine;

namespace Rishi {
	// Error-tolerant feedback: "you tried X, here's why it didn't work and what to do", shown as Alyssa's orange
	// warning panel ("Headline\nAdvice" becomes its title and body). Each key has a cooldown so it doesn't spam.
	// Like her TutorialHint, only one shows at a time, and none while one of the modal lessons is open.
	public static class Hint {

		private static readonly Dictionary<string, float> lastShown = new Dictionary<string, float>();

		public static void Show(string key, string message, Vector3 position, float cooldown = 4f) {
			if (TutorialPanel.ModalOpen) return;
			if (lastShown.TryGetValue(key, out float t) && Time.time - t < cooldown) return;
			lastShown[key] = Time.time;
			IslandText.Warn(message, position);
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() {
			lastShown.Clear();
		}
	}
}
