using System.Collections;
using UnityEngine;

namespace Rishi {
	// For animals whose models only came with an idle clip (pig, sheep): bob and rock the body while walking,
	// and tip over when they die.
	public class ProceduralGait : MonoBehaviour {

		[SerializeField] Transform body;
		[SerializeField] float bobHeight = 0.06f;
		[SerializeField] float rockAngle = 6f;
		[SerializeField] float stepsPerMeter = 2.2f;

		private Vector3 baseLocalPos;
		private Quaternion baseLocalRot;
		private float phase;
		private bool toppled;

		public void Configure(Transform model) {
			body = model;
		}

		void Awake() {
			if (body == null) body = transform.GetChild(0);
			baseLocalPos = body.localPosition;
			baseLocalRot = body.localRotation;
		}

		public void Tick(float speed) {
			if (toppled || body == null) return;
			phase += speed * stepsPerMeter * Time.deltaTime * Mathf.PI * 2f;
			float amount = Mathf.Clamp01(speed / 1.2f);
			body.localPosition = baseLocalPos + Vector3.up * Mathf.Abs(Mathf.Sin(phase)) * bobHeight * amount;
			body.localRotation = baseLocalRot * Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * rockAngle * amount);
		}

		public void Topple() {
			if (toppled || body == null) return;
			toppled = true;
			StartCoroutine(TipOver());
		}

		private IEnumerator TipOver() {
			Quaternion start = body.localRotation;
			Quaternion end = baseLocalRot * Quaternion.Euler(0f, 0f, 90f);
			float t = 0f;
			while (t < 0.5f) {
				t += Time.deltaTime;
				body.localRotation = Quaternion.Slerp(start, end, t / 0.5f);
				yield return null;
			}
		}
	}
}
