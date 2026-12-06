using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// Bobs on the waves and drifts slowly (driftwood, the loot that spills out of it, and loot that falls in the sea).
	// When it drifts into an island's shallows it washes up: it stops drifting and keeps bobbing, close enough to wade out to.
	public class Floater : MonoBehaviour {

		public static readonly List<Floater> All = new List<Floater>();

		// how often and how far ahead it looks for the shore
		private const float ProbeInterval = 0.2f;
		private const float ProbeAhead = 1f;
		// something that starts underwater (loot from a kelp clump) rises this fast instead of jumping up
		private const float RiseSpeed = 2f;

		[SerializeField] Vector3 drift = new Vector3(0.4f, 0f, 0f);
		[SerializeField] float sink = 0.1f;
		[SerializeField] float wobble = 6f;
		[Tooltip("Washes up where the seabed ahead rises this close under the surface.")]
		[SerializeField] float beachDepth = 0.5f;

		private float seed;
		private float nextProbe;
		private float floor = float.NegativeInfinity;
		private bool rising;

		public void SetDrift(Vector3 velocity) {
			drift = velocity;
		}

		// never sink below this (the seabed under it)
		public void SetFloor(float y) {
			floor = y;
		}

		void OnEnable() {
			All.Add(this);
			rising = transform.position.y < WaterLevel.WaveHeightAt(transform.position) - sink - 0.05f;
			seed = Random.value * 10f;
			// spread the shore checks out over the frames
			nextProbe = Time.time + seed * ProbeInterval * 0.1f;
			Rigidbody rb = GetComponent<Rigidbody>();
			if (rb != null) rb.isKinematic = true;
		}

		void OnDisable() {
			All.Remove(this);
		}

		void Update() {
			if (drift.sqrMagnitude > 0f && Time.time >= nextProbe) {
				nextProbe = Time.time + ProbeInterval;
				Vector3 ahead = transform.position + drift.normalized * ProbeAhead;
				if (IslandRoot.SeabedAt(ahead, out float shore) && shore > WaterLevel.Y - beachDepth) {
					drift = Vector3.zero;
					// and never bob down into the sand under it
					if (IslandRoot.SeabedAt(transform.position, out float here)) floor = here;
				}
			}
			Vector3 p = transform.position + drift * Time.deltaTime;
			float target = Mathf.Max(WaterLevel.WaveHeightAt(p) - sink, floor);
			if (rising) {
				p.y = Mathf.MoveTowards(transform.position.y, target, RiseSpeed * Time.deltaTime);
				rising = p.y < target - 0.01f;
			} else {
				p.y = target;
			}
			transform.position = p;
			float t = Time.time + seed;
			transform.rotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * wobble, transform.eulerAngles.y, Mathf.Cos(t * 1.1f) * wobble);
		}
	}
}
