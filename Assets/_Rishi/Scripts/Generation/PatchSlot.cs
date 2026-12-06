using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	[System.Serializable]
	public class SlotOption {
		public GameObject prefab;
		public float weight = 1f;
		[Tooltip("Empty = always allowed.")]
		public string unlockId;
	}

	// A spot inside a patch that gets filled with one randomly picked prefab (or left empty).
	// Patches are hand-designed; slots are where the randomness comes in.
	public class PatchSlot : MonoBehaviour {

		public List<SlotOption> options = new List<SlotOption>();
		[Range(0f, 1f)] public float chanceEmpty = 0f;
		public bool randomYaw = true;
		public Vector2 scaleRange = new Vector2(1f, 1f);
		[Tooltip("Drop onto the island surface below.")]
		public bool snapToGround = true;
		[Tooltip("If the prop's GroundFit rejects the ground here, how many nearby spots to try.")]
		public int fitTries = 5;
		[Tooltip("How far from the slot those spots can be (m).")]
		public float jitter = 1.5f;
		[Tooltip("Never put the prop on ground steeper than this (degrees): try the nearby spots, else leave the slot empty. 0 = any.")]
		public float maxSlope = 30f;

		// rng comes from the island seed so the same seed always builds the same island
		public GameObject Fill(System.Random rng, Collider ground) {
			if (rng.NextDouble() < chanceEmpty) return null;

			List<SlotOption> allowed = new List<SlotOption>();
			float total = 0f;
			foreach (SlotOption option in options) {
				if (option.prefab == null || !Unlocks.IsUnlocked(option.unlockId)) continue;
				allowed.Add(option);
				total += Mathf.Max(0f, option.weight);
			}
			if (allowed.Count == 0 || total <= 0f) return null;

			double roll = rng.NextDouble() * total;
			SlotOption pick = allowed[allowed.Count - 1];
			foreach (SlotOption option in allowed) {
				roll -= Mathf.Max(0f, option.weight);
				if (roll <= 0) { pick = option; break; }
			}

			Vector3 pos = transform.position;
			if (snapToGround && ground != null) {
				// slot hangs off the island edge
				if (!GroundAt(ground, pos, out RaycastHit hit)) return null;
				// on a steep bank: shift to level ground nearby, or stay empty
				if (TooSteep(hit) && !FindLevelSpot(rng, ground, out hit)) return null;
				pos = hit.point;
			}

			float yaw = randomYaw ? (float)rng.NextDouble() * 360f : transform.eulerAngles.y;
			GameObject obj = Instantiate(pick.prefab, pos, Quaternion.Euler(0f, yaw, 0f), transform);
			float scale = Mathf.Lerp(scaleRange.x, scaleRange.y, (float)rng.NextDouble());
			obj.transform.localScale = Vector3.Scale(obj.transform.localScale, Vector3.one * scale);

			// settle onto the ground so no edge hovers; if the ground here is too rough, try a few spots nearby
			if (snapToGround && ground != null && !Settle(obj, rng, ground)) {
				Destroy(obj);
				return null;
			}
			return obj;
		}

		private bool Settle(GameObject obj, System.Random rng, Collider ground) {
			if (GroundFit.Settle(obj, ground)) return true;
			for (int i = 0; i < fitTries; i++) {
				float a = (float)rng.NextDouble() * Mathf.PI * 2f;
				float r = jitter * Mathf.Sqrt((float)rng.NextDouble());
				Vector3 p = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
				if (!GroundAt(ground, p, out RaycastHit hit) || TooSteep(hit)) continue;
				float yaw = randomYaw ? (float)rng.NextDouble() * 360f : transform.eulerAngles.y;
				obj.transform.SetPositionAndRotation(hit.point, Quaternion.Euler(0f, yaw, 0f));
				if (GroundFit.Settle(obj, ground)) return true;
			}
			return false;
		}

		private bool FindLevelSpot(System.Random rng, Collider ground, out RaycastHit hit) {
			for (int i = 0; i < fitTries; i++) {
				float a = (float)rng.NextDouble() * Mathf.PI * 2f;
				float r = jitter * Mathf.Sqrt((float)rng.NextDouble());
				Vector3 p = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
				if (GroundAt(ground, p, out hit) && !TooSteep(hit)) return true;
			}
			hit = default;
			return false;
		}

		private bool TooSteep(RaycastHit hit) {
			return maxSlope > 0f && Vector3.Angle(hit.normal, Vector3.up) > maxSlope;
		}

		private static bool GroundAt(Collider ground, Vector3 p, out RaycastHit hit) {
			Ray ray = new Ray(new Vector3(p.x, ground.bounds.max.y + 5f, p.z), Vector3.down);
			return ground.Raycast(ray, out hit, ground.bounds.size.y + 20f);
		}

		void OnDrawGizmos() {
			Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.8f);
			Gizmos.DrawWireSphere(transform.position, 0.3f);
		}
	}
}
