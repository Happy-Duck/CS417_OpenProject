using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	[System.Serializable]
	public class LootEntry {
		public GameObject prefab;
		public float weight = 1f;
		public int minCount = 1;
		public int maxCount = 1;
	}

	// Spawns pickups in this object's place. Used for death loot and shatter pieces.
	public class LootDropper : MonoBehaviour {

		[Tooltip("Always dropped.")]
		[SerializeField] List<LootEntry> guaranteed = new List<LootEntry>();
		[Tooltip("Rolled 'Rolls' times, one entry per roll, picked by weight.")]
		[SerializeField] List<LootEntry> weighted = new List<LootEntry>();
		[SerializeField] int rolls = 1;
		[SerializeField] Vector3 spawnOffset = new Vector3(0f, 0.4f, 0f);
		[SerializeField] float scatterRadius = 0.4f;
		[SerializeField] float popSpeed = 2.5f;
		[Tooltip("Loot from villagers' property (chests, stalls) counts as stolen.")]
		[SerializeField] bool markStolen = false;
		[Tooltip("Loot bobs on the water instead of dropping (driftwood out at sea).")]
		[SerializeField] bool floatLoot = false;
		[Tooltip("Plays once as the loot bursts out. Not for floating loot (that splashes when it surfaces).")]
		[SerializeField] AudioClip spillSound;

		public List<LootEntry> Guaranteed => guaranteed;
		public List<LootEntry> Weighted => weighted;

		public void SetFloat(bool floating) {
			floatLoot = floating;
		}

		public void SetStolen(bool stolen) {
			markStolen = stolen;
		}

		public void SetRolls(int count) {
			rolls = count;
		}

		public void SetScatter(Vector3 offset, float radius, float speed) {
			spawnOffset = offset;
			scatterRadius = radius;
			popSpeed = speed;
		}

		public void Drop() {
			DropAt(transform.position);
		}

		public List<GameObject> DropAt(Vector3 origin) {
			List<GameObject> spawned = new List<GameObject>();
			foreach (LootEntry entry in guaranteed) SpawnEntry(entry, origin, spawned);
			for (int i = 0; i < rolls; i++) {
				LootEntry entry = PickWeighted(weighted);
				if (entry != null) SpawnEntry(entry, origin, spawned);
			}
			if (spillSound != null && !floatLoot && spawned.Count > 0) Sfx.Play(spillSound, origin + spawnOffset);
			return spawned;
		}

		private void SpawnEntry(LootEntry entry, Vector3 origin, List<GameObject> spawned) {
			if (entry.prefab == null) return;
			int count = Random.Range(entry.minCount, entry.maxCount + 1);
			for (int i = 0; i < count; i++) {
				Vector2 ring = Random.insideUnitCircle * scatterRadius;
				Vector3 pos = origin + spawnOffset + new Vector3(ring.x, 0f, ring.y);
				GameObject obj = Instantiate(entry.prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
				obj.SetActive(true);
				if (markStolen) {
					ResourcePickup pickup = obj.GetComponent<ResourcePickup>();
					if (pickup != null) pickup.SetStolen(true);
				}
				if (floatLoot) {
					Floater f = obj.AddComponent<Floater>();
					f.SetDrift(new Vector3(ring.x, 0f, ring.y) * 0.3f);
				} else {
					Pop(obj, popSpeed);
				}
				spawned.Add(obj);
			}
		}

		// little upward hop so loot visibly bursts out
		public static void Pop(GameObject obj, float speed) {
			Rigidbody rb = obj.GetComponent<Rigidbody>();
			if (rb == null || rb.isKinematic) return;
			Vector3 dir = (Vector3.up * 1.5f + Random.insideUnitSphere).normalized;
			rb.AddForce(dir * speed, ForceMode.VelocityChange);
			rb.AddTorque(Random.insideUnitSphere * speed, ForceMode.VelocityChange);
		}

		// weighted pick, same idea as the egg variants in my MP2 ChickenBehavior
		public static LootEntry PickWeighted(List<LootEntry> entries) {
			float total = 0f;
			foreach (LootEntry entry in entries) total += Mathf.Max(0f, entry.weight);
			if (total <= 0f) return null;
			float roll = Random.value * total;
			foreach (LootEntry entry in entries) {
				roll -= Mathf.Max(0f, entry.weight);
				if (roll <= 0f) return entry;
			}
			return entries[entries.Count - 1];
		}
	}
}
