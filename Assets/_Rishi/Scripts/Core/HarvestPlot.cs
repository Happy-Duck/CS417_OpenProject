using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// A crop plot (rice paddy, wheat field, leek patch...). Spawns pickable crop pickups in its slots.
	// Picking lowers Yield; Regrowth climbs while there are empty slots, and every time it fills
	// it resets and a new crop pops up in an empty slot (timed spawning).
	[RequireComponent(typeof(InstanceStats))]
	public class HarvestPlot : MonoBehaviour {

		[SerializeField] List<SlotOption> crops = new List<SlotOption>();
		[SerializeField] List<Transform> slots = new List<Transform>();
		[Tooltip("Market stalls use Stock / Restock instead of Yield / Regrowth.")]
		[SerializeField] string yieldStat = "Yield";
		[SerializeField] string regrowStat = "Regrowth";
		[Tooltip("Goods taken from here count as stolen (market stall).")]
		[SerializeField] bool markStolen = false;
		[Tooltip("Used when no slots are assigned: makes a grid of slots over this area.")]
		[SerializeField] Vector2 plotSize = new Vector2(2f, 2f);
		[SerializeField] int columns = 3;
		[SerializeField] int rows = 3;
		[SerializeField] float regrowPerSecond = 8f;
		[SerializeField] AudioClip regrowSound;
		[Tooltip("Plays when a planted crop is picked (a pull or a rustle). Empty = the crop's own pickup sound.")]
		[SerializeField] AudioClip pickSound;

		private InstanceStats stats;
		private readonly Dictionary<Transform, ResourcePickup> planted = new Dictionary<Transform, ResourcePickup>();

		public void Configure(List<GameObject> cropPrefabs, Vector2 size, int cols, int rowCount, float regrowRate) {
			crops = new List<SlotOption>();
			foreach (GameObject prefab in cropPrefabs) crops.Add(new SlotOption { prefab = prefab });
			plotSize = size;
			columns = cols;
			rows = rowCount;
			regrowPerSecond = regrowRate;
		}

		public void SetCrops(List<SlotOption> options) {
			crops = options;
		}

		public void SetSlots(List<Transform> slotList) {
			slots = slotList;
		}

		public void SetStats(string yieldName, string regrowName, bool stolenGoods) {
			yieldStat = yieldName;
			regrowStat = regrowName;
			markStolen = stolenGoods;
		}

		void Awake() {
			stats = GetComponent<InstanceStats>();
			if (slots.Count == 0) MakeGridSlots();
			stats.AddStat(yieldStat, 0f, slots.Count);
			stats.AddStat(regrowStat, 0f, 100f);
			stats.Find(yieldStat).max = slots.Count;
		}

		void Start() {
			foreach (Transform slot in slots) Plant(slot);
			stats.OnStatReachedMax += HandleMax;
			UpdateRegrowRate();
		}

		void OnDestroy() {
			if (stats != null) stats.OnStatReachedMax -= HandleMax;
		}

		private void MakeGridSlots() {
			for (int r = 0; r < rows; r++) {
				for (int c = 0; c < columns; c++) {
					Transform slot = new GameObject("Slot_" + r + "_" + c).transform;
					slot.SetParent(transform, false);
					float x = columns > 1 ? Mathf.Lerp(-plotSize.x / 2f, plotSize.x / 2f, c / (float)(columns - 1)) : 0f;
					float z = rows > 1 ? Mathf.Lerp(-plotSize.y / 2f, plotSize.y / 2f, r / (float)(rows - 1)) : 0f;
					slot.localPosition = new Vector3(x, 0f, z);
					slots.Add(slot);
				}
			}
		}

		private void HandleMax(string name) {
			if (name != regrowStat) return;
			RegrowOne();
			stats.Set(regrowStat, 0f);
		}

		private void RegrowOne() {
			foreach (Transform slot in slots) {
				if (!planted.ContainsKey(slot) || planted[slot] == null) {
					Plant(slot);
					if (regrowSound != null) Sfx.Play(regrowSound, slot.position);
					return;
				}
			}
		}

		private void Plant(Transform slot) {
			GameObject prefab = PickCrop();
			if (prefab == null) return;
			GameObject crop = Instantiate(prefab, slot.position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), slot);
			crop.SetActive(true);
			// planted crops and shelf goods stay put until someone takes them
			Rigidbody rb = crop.GetComponent<Rigidbody>();
			if (rb != null) rb.isKinematic = true;
			ResourcePickup pickup = crop.GetComponent<ResourcePickup>();
			if (pickup == null) {
				Debug.LogWarning("HarvestPlot crop prefab " + prefab.name + " has no ResourcePickup", this);
				return;
			}
			if (markStolen) pickup.SetStolen(true);
			planted[slot] = pickup;
			pickup.Collected += HandlePicked;
			if (pickSound != null) pickup.SetCollectSound(pickSound);
			stats.Change(yieldStat, 1f);
			UpdateRegrowRate();
		}

		// Grabbing the plant itself (the big kelp of a seaweed clump) pulls off one of its pickups, the same as
		// grabbing that pickup: +1, the pop, the sound. A GrabCheck on Yield calls this and explains when it's picked clean.
		public void PickOne() {
			foreach (ResourcePickup pickup in planted.Values) {
				if (pickup == null || pickup.IsCollected) continue;
				// kelp strands grow underwater: show the "+1" at the surface, where it can be seen
				if (WaterLevel.Exists) {
					Vector3 p = pickup.transform.position;
					p.y = Mathf.Max(p.y, WaterLevel.Y + 0.1f);
					pickup.transform.position = p;
				}
				pickup.Collect();
				return;
			}
		}

		private void HandlePicked(ResourcePickup pickup) {
			if (markStolen) ExplorationEvents.RaiseRobbed(gameObject);
			stats.Change(yieldStat, -1f);
			UpdateRegrowRate();
		}

		// only regrow while something is missing
		private void UpdateRegrowRate() {
			bool full = stats.Get(yieldStat) >= slots.Count;
			stats.SetRate(regrowStat, full ? 0f : regrowPerSecond);
			if (full) stats.Set(regrowStat, 0f);
		}

		// weighted pick among crops whose unlock has been reached
		private GameObject PickCrop() {
			float total = 0f;
			foreach (SlotOption c in crops) if (c.prefab != null && Unlocks.IsUnlocked(c.unlockId)) total += Mathf.Max(0f, c.weight);
			if (total <= 0f) return null;
			float roll = Random.value * total;
			foreach (SlotOption c in crops) {
				if (c.prefab == null || !Unlocks.IsUnlocked(c.unlockId)) continue;
				roll -= Mathf.Max(0f, c.weight);
				if (roll <= 0f) return c.prefab;
			}
			return null;
		}
	}
}
