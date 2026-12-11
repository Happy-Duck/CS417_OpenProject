using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// Error-tolerant feedback: "you tried X, here's why it didn't work and what to do", shown as Alyssa's orange
	// warning panel ("Headline\nAdvice" becomes its title and body). Each key has a cooldown so it doesn't spam.
	// Like her TutorialHint, only one shows at a time. Unlike hers it shows even while one of the lessons waits for
	// "Got it": it answers something the player just did, and a lesson left open elsewhere (the welcome card, a
	// customer's) would otherwise hide every one of them.
	public static class Hint {

		private static readonly Dictionary<string, float> lastShown = new Dictionary<string, float>();

		public static void Show(string key, string message, Vector3 position, float cooldown = 4f) {
			Show(key, message, null, position, cooldown);
		}

		// riding along with `follow`, `offset` from it, for things that move (the ship's rowboat, a pistol in hand)
		public static void Show(string key, string message, Transform follow, Vector3 offset, float cooldown = 4f) {
			if (lastShown.TryGetValue(key, out float t) && Time.time - t < cooldown) return;
			lastShown[key] = Time.time;
			IslandText.Warn(message, follow, offset);
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() {
			lastShown.Clear();
		}
	}
}
