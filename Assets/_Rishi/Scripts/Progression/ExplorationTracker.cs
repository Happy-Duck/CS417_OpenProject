using System.Collections.Generic;
using Shared;
using UnityEngine;

namespace Rishi {
	// Turns exploration events into the shared exploration Stats (so thresholds, achievements and the
	// end-of-day screen can read them), and remembers what happened during the current island visit.
	public class ExplorationTracker : MonoBehaviour {

		public static ExplorationTracker Instance { get; private set; }

		[SerializeField] Stat islandsExplored;
		[SerializeField] Stat villagersKilled;
		[SerializeField] Stat animalsKilled;
		[SerializeField] Stat barrelsBroken;
		[SerializeField] Stat wrecksLooted;
		[SerializeField] Stat coconutsCollected;
		[SerializeField] Stat eggsCollected;
		[SerializeField] Stat stallsRobbed;
		[SerializeField] Stat treasuresFound;
		[SerializeField] Stat cleanDepartures;
		[SerializeField] Stat ingredientsDiscovered;
		[SerializeField] Stat longestShot;
		[Tooltip("Everything that counts toward 'collect every ingredient'.")]
		[SerializeField] List<Resource> ingredients = new List<Resource>();

		[Header("Resources with their own counters")]
		[SerializeField] Resource coconut;
		[SerializeField] Resource egg;
		[Tooltip("Bean Counter: edamame and soy sauce on the same island visit.")]
		[SerializeField] Resource edamame;
		[SerializeField] Resource soySauce;

		private readonly HashSet<IslandRoot> visited = new HashSet<IslandRoot>();
		private readonly HashSet<Resource> discovered = new HashSet<Resource>();
		private readonly HashSet<GameObject> robbedStalls = new HashSet<GameObject>();
		private readonly HashSet<Resource> visitCollected = new HashSet<Resource>();
		private IslandRoot currentIsland;
		private bool stoleThisVisit;
		private bool seenThisVisit;

		public bool BeanCounter { get; private set; }
		public int IngredientCount => ingredients.Count;
		public IslandRoot CurrentIsland => currentIsland;

		public void Configure(Dictionary<string, Stat> stats, List<Resource> ingredientList) {
			islandsExplored = stats["Islands Explored"];
			villagersKilled = stats["Villagers Killed"];
			animalsKilled = stats["Animals Killed"];
			barrelsBroken = stats["Barrels Broken"];
			wrecksLooted = stats["Wrecks Looted"];
			coconutsCollected = stats["Coconuts Collected"];
			eggsCollected = stats["Eggs Collected"];
			stallsRobbed = stats["Stalls Robbed"];
			treasuresFound = stats["Treasures Found"];
			cleanDepartures = stats["Clean Departures"];
			ingredientsDiscovered = stats["Ingredients Discovered"];
			longestShot = stats["Longest Shot"];
			ingredients = ingredientList;
		}

		void Awake() {
			Instance = this;
			coconut = OrFromIngredients(coconut, "Coconut");
			egg = OrFromIngredients(egg, "Egg");
			edamame = OrFromIngredients(edamame, "Edamame");
			soySauce = OrFromIngredients(soySauce, "Soy Sauce");
			// these counters are per play session (there's no save system yet)
			foreach (Stat s in new[] { islandsExplored, villagersKilled, animalsKilled, barrelsBroken, wrecksLooted, coconutsCollected, eggsCollected, stallsRobbed, treasuresFound, cleanDepartures, ingredientsDiscovered, longestShot }) {
				if (s != null) s.ResetValue();
			}
		}

		void OnEnable() {
			ExplorationEvents.IslandEntered += HandleEntered;
			ExplorationEvents.IslandExited += HandleExited;
			ExplorationEvents.Killed += HandleKilled;
			ExplorationEvents.Broken += HandleBroken;
			ExplorationEvents.Collected += HandleCollected;
			ExplorationEvents.Robbed += HandleRobbed;
			ExplorationEvents.Hit += HandleHit;
			VillagerBrain.AnyFlagChanged += HandleFlag;
		}

		void OnDisable() {
			ExplorationEvents.IslandEntered -= HandleEntered;
			ExplorationEvents.IslandExited -= HandleExited;
			ExplorationEvents.Killed -= HandleKilled;
			ExplorationEvents.Broken -= HandleBroken;
			ExplorationEvents.Collected -= HandleCollected;
			ExplorationEvents.Robbed -= HandleRobbed;
			ExplorationEvents.Hit -= HandleHit;
			VillagerBrain.AnyFlagChanged -= HandleFlag;
		}

		// an unset field falls back to the ingredient of that name (with a warning, so it gets wired properly)
		private Resource OrFromIngredients(Resource assigned, string resourceName) {
			if (assigned != null) return assigned;
			Resource found = ingredients.Find(r => r != null && r.name == resourceName);
			Debug.LogWarning("ExplorationTracker: " + resourceName + " isn't assigned; " + (found != null ? "using the ingredient of that name." : "its counter won't count."), this);
			return found;
		}

		private static void Bump(Stat stat, float amount = 1f) {
			if (stat != null) stat.Add(amount);
		}

		private void HandleEntered(GameObject obj) {
			IslandRoot island = obj.GetComponent<IslandRoot>();
			if (island == null) return;
			if (visited.Add(island)) Bump(islandsExplored);
			currentIsland = island;
			stoleThisVisit = false;
			seenThisVisit = false;
			visitCollected.Clear();
		}

		private void HandleExited(GameObject obj) {
			IslandRoot island = obj.GetComponent<IslandRoot>();
			if (island == null || island != currentIsland) return;
			// the villagers watched you the whole time and you took nothing
			if (seenThisVisit && !stoleThisVisit) Bump(cleanDepartures);
			currentIsland = null;
		}

		private void HandleKilled(GameObject victim, PropKind kind) {
			if (kind == PropKind.Villager) Bump(villagersKilled);
			else if (PropTag.IsAnimal(kind)) Bump(animalsKilled);
		}

		private void HandleBroken(GameObject obj, PropKind kind) {
			if (kind == PropKind.RumBarrel) Bump(barrelsBroken);
			else if (kind == PropKind.Shipwreck) Bump(wrecksLooted);
			else if (kind == PropKind.VillagerChest || kind == PropKind.MarketStall) stoleThisVisit = true;
		}

		private void HandleCollected(Resource resource, float amount, Vector3 position, bool stolen) {
			if (resource == null) return;
			if (stolen) stoleThisVisit = true;
			if (resource == coconut) Bump(coconutsCollected, amount);
			if (resource == egg) Bump(eggsCollected, amount);
			if (ingredients.Contains(resource) && discovered.Add(resource) && ingredientsDiscovered != null) ingredientsDiscovered.Value = discovered.Count;
			if (currentIsland != null) {
				visitCollected.Add(resource);
				if (edamame != null && soySauce != null && visitCollected.Contains(edamame) && visitCollected.Contains(soySauce)) BeanCounter = true;
			}
		}

		private void HandleRobbed(GameObject source) {
			stoleThisVisit = true;
			if (robbedStalls.Add(source)) Bump(stallsRobbed);
		}

		private void HandleHit(GameObject victim, GameObject source, float damage, Vector3 point) {
			MusketBall ball = source != null ? source.GetComponent<MusketBall>() : null;
			if (ball == null || longestShot == null) return;
			float d = ball.DistanceTravelled;
			if (d > longestShot.Value) longestShot.Value = d;
		}

		private void HandleFlag(VillagerBrain villager, VillagerBrain.Flag flag) {
			if (flag == VillagerBrain.Flag.Calm || currentIsland == null) return;
			if (villager.GetComponentInParent<IslandRoot>() == currentIsland) seenThisVisit = true;
		}

		public void TreasureFound() {
			Bump(treasuresFound);
		}
	}
}
