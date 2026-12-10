using Shared;
using UnityEngine;

namespace Rishi {
	// Static event hub for everything that happens while exploring.
	// Villager flags, the exploration tracker and achievements all listen here.
	public static class ExplorationEvents {

		// where, who fired
		public static event System.Action<Vector3, GameObject> Gunshot;
		// victim, source (the shooter or tool), damage, hit point
		public static event System.Action<GameObject, GameObject, float, Vector3> Hit;
		// victim, its kind
		public static event System.Action<GameObject, PropKind> Killed;
		// object, its kind
		public static event System.Action<GameObject, PropKind> Broken;
		// resource, amount, where, was it stolen (market stall / chest goods)
		public static event System.Action<Resource, float, Vector3, bool> Collected;
		// a market stall (or other villager property) had goods taken from it
		public static event System.Action<GameObject> Robbed;
		// island root
		public static event System.Action<GameObject> IslandEntered;
		public static event System.Action<GameObject> IslandExited;

		public static void RaiseGunshot(Vector3 position, GameObject shooter) {
			Gunshot?.Invoke(position, shooter);
		}

		public static void RaiseHit(GameObject victim, GameObject source, float damage, Vector3 point) {
			Hit?.Invoke(victim, source, damage, point);
		}

		public static void RaiseKilled(GameObject victim) {
			Killed?.Invoke(victim, PropTag.KindOf(victim));
		}

		public static void RaiseBroken(GameObject obj) {
			Broken?.Invoke(obj, PropTag.KindOf(obj));
		}

		public static void RaiseCollected(Resource resource, float amount, Vector3 position, bool stolen) {
			Collected?.Invoke(resource, amount, position, stolen);
		}

		public static void RaiseRobbed(GameObject source) {
			Robbed?.Invoke(source);
		}

		public static void RaiseIslandEntered(GameObject island) {
			IslandEntered?.Invoke(island);
		}

		public static void RaiseIslandExited(GameObject island) {
			IslandExited?.Invoke(island);
		}

		// play mode can start without a domain reload, so drop old listeners ourselves
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() {
			Gunshot = null;
			Hit = null;
			Killed = null;
			Broken = null;
			Collected = null;
			Robbed = null;
			IslandEntered = null;
			IslandExited = null;
		}
	}
}
