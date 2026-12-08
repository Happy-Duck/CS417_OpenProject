using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// Every so often a piece of driftwood or debris turns up in the water near the player and drifts in.
	public class DriftwoodSpawner : MonoBehaviour {

		[SerializeField] List<GameObject> prefabs = new List<GameObject>();
		[SerializeField] Vector2 interval = new Vector2(15f, 40f);
		[SerializeField] Vector2 distance = new Vector2(14f, 30f);
		[SerializeField] int maxAlive = 4;
		[SerializeField] float driftSpeed = 0.5f;

		private readonly List<GameObject> alive = new List<GameObject>();

		private static bool OverLand(Vector3 p) {
			return IslandRoot.SeabedAt(p, out float ground) && ground > WaterLevel.Y - 2.5f;
		}
		private float nextSpawn;

		public void Configure(List<GameObject> debris) {
			prefabs = debris;
		}

		void Start() {
			nextSpawn = Time.time + Random.Range(interval.x * 0.3f, interval.x);
		}

		void Update() {
			if (Time.time < nextSpawn) return;
			nextSpawn = Time.time + Random.Range(interval.x, interval.y);
			alive.RemoveAll(g => g == null);
			if (alive.Count >= maxAlive || prefabs.Count == 0 || Camera.main == null) return;

			Vector3 player = Camera.main.transform.position;
			for (int attempt = 0; attempt < 12; attempt++) {
				Vector2 dir = Random.insideUnitCircle.normalized;
				Vector3 p = player + new Vector3(dir.x, 0f, dir.y) * Random.Range(distance.x, distance.y);
				p.y = WaterLevel.Y;
				// open water only: no island ground near the surface here
				if (OverLand(p)) continue;
				GameObject debris = Instantiate(prefabs[Random.Range(0, prefabs.Count)], p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
				Floater f = debris.GetComponent<Floater>();
				if (f != null) {
					Vector3 toward = player - p;
					toward.y = 0f;
					f.SetDrift(toward.normalized * driftSpeed);
				}
				alive.Add(debris);
				return;
			}
		}
	}
}
