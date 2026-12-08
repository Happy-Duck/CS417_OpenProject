using UnityEngine;

namespace Rishi {
	// Any = any dry land. Shallows = the sea floor just off the beach (kelp).
	public enum IslandZone { Any, Shore, Inland, Shallows }

	// Sits on the root of a hand-designed patch prefab (palm grove, rice terrace, village...).
	// The island generator uses it to find a spot the patch fits.
	public class PatchInfo : MonoBehaviour {
		[Tooltip("Rough footprint radius in meters.")]
		public float radius = 4f;
		public IslandZone zone = IslandZone.Any;
		[Tooltip("Skip spots where the ground rises more than this across the patch (m). Keeps huts and fields off hillsides. 0 = any.")]
		public float maxRise = 0f;
		[Tooltip("Only spots at most this high above the sea (m), e.g. the sandy beach band. 0 = any height.")]
		public float maxHeightAboveWater = 0f;
		[Tooltip("Skip spots where the dry ground under the patch is steeper than this (degrees), so the whole patch finds a level spot rather than losing its props to the slope. 0 = any.")]
		public float maxSlope = 0f;

		void OnDrawGizmosSelected() {
			Gizmos.color = zone == IslandZone.Shore ? Color.yellow : zone == IslandZone.Inland ? Color.green : zone == IslandZone.Shallows ? Color.blue : Color.cyan;
			const int steps = 32;
			Vector3 prev = transform.position + new Vector3(radius, 0f, 0f);
			for (int i = 1; i <= steps; i++) {
				float a = i / (float)steps * Mathf.PI * 2f;
				Vector3 next = transform.position + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
				Gizmos.DrawLine(prev, next);
				prev = next;
			}
		}
	}
}
