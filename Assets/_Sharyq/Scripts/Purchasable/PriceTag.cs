using TMPro;
using UnityEngine;

namespace _Sharyq {
	public class PriceTag : MonoBehaviour {
		[SerializeField] TMP_Text label;
		[SerializeField] bool billboard = true;
		// 0 = always show
		[SerializeField] float showDistance = 0f;

		private Transform cameraTransform;
		private bool stocked;

		public void Show(string text) {
			label.text = text;
			stocked = true;
		}

		public void Hide() {
			stocked = false;
			label.gameObject.SetActive(false);
		}

		void LateUpdate() {
			if (label == null) return;

			if (cameraTransform == null && Camera.main != null) {
				cameraTransform = Camera.main.transform;
			}

			bool visible = stocked;
			if (visible && showDistance > 0f && cameraTransform != null) {
				float distance = Vector3.Distance(cameraTransform.position, transform.position);
				if (distance > showDistance) visible = false;
			}

			if (label.gameObject.activeSelf != visible) label.gameObject.SetActive(visible);
			if (!visible || !billboard || cameraTransform == null) return;

			// yaw-only billboard
			Vector3 toPanel = transform.position - cameraTransform.position;
			toPanel.y = 0f;
			if (toPanel.sqrMagnitude > 0.0001f) {
				transform.rotation = Quaternion.LookRotation(toPanel);
			}
		}
	}
}