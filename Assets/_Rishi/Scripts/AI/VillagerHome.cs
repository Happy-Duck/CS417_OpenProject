using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// Marks a hut and its yard. A villager who lives here gets suspicious when the player walks in.
	public class VillagerHome : MonoBehaviour {

		public static readonly List<VillagerHome> All = new List<VillagerHome>();

		public float radius = 3.5f;

		void OnEnable() { All.Add(this); }
		void OnDisable() { All.Remove(this); }

		public bool Contains(Vector3 point) {
			Vector3 d = point - transform.position;
			d.y = 0f;
			return d.magnitude <= radius;
		}

		public static VillagerHome Nearest(Vector3 point, float maxDistance) {
			VillagerHome best = null;
			float bestDist = maxDistance;
			foreach (VillagerHome home in All) {
				float d = Vector3.Distance(home.transform.position, point);
				if (d < bestDist) {
					bestDist = d;
					best = home;
				}
			}
			return best;
		}

		void OnDrawGizmosSelected() {
			Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
			Gizmos.DrawWireSphere(transform.position, radius);
		}
	}
}
