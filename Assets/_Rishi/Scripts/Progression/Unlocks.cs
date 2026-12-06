using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// Which content ids have been unlocked by progression thresholds ("farm_isles", "far_waters"...).
	// The world generator, patch slots and NPC tables check this before spawning gated content.
	public static class Unlocks {

		private static readonly HashSet<string> unlocked = new HashSet<string>();

		public static event System.Action<string> Unlocked;

		public static IEnumerable<string> All => unlocked;

		// empty id = not gated
		public static bool IsUnlocked(string id) {
			return string.IsNullOrEmpty(id) || unlocked.Contains(id);
		}

		public static void Unlock(string id) {
			if (string.IsNullOrEmpty(id) || !unlocked.Add(id)) return;
			Unlocked?.Invoke(id);
		}

		// play mode can start without a domain reload, so clear static state ourselves
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() {
			unlocked.Clear();
			Unlocked = null;
		}
	}
}
