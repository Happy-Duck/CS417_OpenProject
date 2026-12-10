using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// Timed spawning: a StatReaction (Egg Progress / Ripeness reaches max) calls Spawn(),
	// which drops a new instance next to this one.
	public class SpawnNearby : MonoBehaviour {

		[SerializeField] GameObject prefab;
		[SerializeField] Vector3 offset = new Vector3(0f, 0.3f, 0f);
		[SerializeField] float radius = 0.5f;
		[Tooltip("Stop spawning while this many of our spawns are still lying around. 0 = no cap.")]
		[SerializeField] int maxAlive = 4;
		[SerializeField] float popSpeed = 1f;
		[SerializeField] AudioClip spawnSound;

		private readonly List<GameObject> alive = new List<GameObject>();

		public void Configure(GameObject spawnPrefab, Vector3 spawnOffset, float spawnRadius, int cap) {
			prefab = spawnPrefab;
			offset = spawnOffset;
			radius = spawnRadius;
			maxAlive = cap;
		}

		public void Spawn() {
			if (prefab == null) return;
			alive.RemoveAll(obj => obj == null);
			if (maxAlive > 0 && alive.Count >= maxAlive) return;

			Vector2 ring = Random.insideUnitCircle.normalized * radius;
			Vector3 pos = transform.position + transform.rotation * offset + new Vector3(ring.x, 0f, ring.y);
			GameObject obj = Instantiate(prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
			obj.SetActive(true);
			LootDropper.Pop(obj, popSpeed);
			alive.Add(obj);
			if (spawnSound != null) Sfx.Play(spawnSound, pos);
		}
	}
}
