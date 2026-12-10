using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// A designer-made path (the child transforms, in order) that villagers walk in a loop.
	// The NavMeshAgent plans its own way between waypoints, so it goes around huts and the player.
	public class WaypointRoute : MonoBehaviour {

		public bool loop = true;

		public int Count => transform.childCount;

		public Vector3 Point(int index) {
			if (Count == 0) return transform.position;
			return transform.GetChild(((index % Count) + Count) % Count).position;
		}

		public int Nearest(Vector3 position) {
			int best = 0;
			float bestDist = float.MaxValue;
			for (int i = 0; i < Count; i++) {
				float d = (Point(i) - position).sqrMagnitude;
				if (d < bestDist) {
					bestDist = d;
					best = i;
				}
			}
			return best;
		}

		public int Next(int index) {
			if (Count == 0) return 0;
			if (loop) return (index + 1) % Count;
			return Mathf.Min(index + 1, Count - 1);
		}

		void OnDrawGizmos() {
			if (Count < 2) return;
			Gizmos.color = new Color(0.2f, 0.9f, 1f);
			for (int i = 0; i < Count; i++) {
				Gizmos.DrawSphere(Point(i), 0.2f);
				if (loop || i < Count - 1) Gizmos.DrawLine(Point(i), Point(i + 1));
			}
		}
	}
}
