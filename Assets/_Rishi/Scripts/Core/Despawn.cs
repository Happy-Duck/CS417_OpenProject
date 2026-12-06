using System.Collections;
using UnityEngine;

namespace Rishi {
	// Shrinks the object away and destroys it. Shrink idea from my MP1b TrashPuzzleManager.
	public class Despawn : MonoBehaviour {

		[SerializeField] float delay = 0f;
		[SerializeField] float shrinkTime = 0.4f;

		private bool despawning = false;

		public void Configure(float waitFirst, float shrink) {
			delay = waitFirst;
			shrinkTime = shrink;
		}

		public void Run() {
			if (despawning) return;
			despawning = true;
			StartCoroutine(ShrinkAway());
		}

		private IEnumerator ShrinkAway() {
			if (delay > 0f) yield return new WaitForSeconds(delay);

			foreach (Collider col in GetComponentsInChildren<Collider>()) col.enabled = false;
			Rigidbody rb = GetComponent<Rigidbody>();
			if (rb != null) rb.isKinematic = true;

			Vector3 start = transform.localScale;
			float t = 0f;
			while (t < shrinkTime) {
				t += Time.deltaTime;
				transform.localScale = Vector3.Lerp(start, Vector3.zero, t / shrinkTime);
				yield return null;
			}
			Destroy(gameObject);
		}
	}
}
