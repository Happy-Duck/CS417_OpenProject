using Shared;
using UnityEngine;

namespace Rishi {
	// Doubloons looted on the islands also go into the ship's wallet (Jiwon's Dubloons), so they can be spent at the
	// shelves and on upgrades. The shared Doubloon resource keeps counting island loot on its own, for the thresholds.
	// A scene without a wallet (RishiScene) just skips it.
	public static class DoubloonBridge {

		private const string DoubloonName = "Doubloon";

		private static Dubloons wallet;
		private static float pending;

		// after ExplorationEvents clears its listeners (SubsystemRegistration)
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void Init() {
			wallet = null;
			pending = 0f;
			ExplorationEvents.Collected -= HandleCollected;
			ExplorationEvents.Collected += HandleCollected;
		}

		private static void HandleCollected(Resource resource, float amount, Vector3 position, bool stolen) {
			if (resource == null || amount <= 0f || resource.name != DoubloonName) return;
			if (wallet == null) wallet = Object.FindAnyObjectByType<Dubloons>();
			if (wallet == null) return;
			pending += amount;
			int whole = Mathf.FloorToInt(pending);
			if (whole <= 0) return;
			pending -= whole;
			wallet.Add(whole);
		}
	}
}
