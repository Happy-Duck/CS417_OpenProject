using Shared;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace _Sharyq {
	public class PurchaseShelf : MonoBehaviour {
		public UnityEvent<string, int> onPurchase;
		public UnityEvent onReturned;

		[SerializeField] private GameObject itemPrefab;
		[SerializeField] private Transform displayPoint;
		[SerializeField] private Transform spawnParent;
		[SerializeField] private float restockDelay = 1f;

		[SerializeField] private int costAmount = 0;
		[SerializeField] private Dubloons dubloons;

		[SerializeField] AudioClip paySound;
		[SerializeField] AudioClip failSound;

		[SerializeField] float returnDelay = 0.5f;
		[SerializeField] float returnSpeed = 6f;

		// optional price label shown while an item is on the shelf
		[SerializeField] private PriceTag priceTag;

		private XRGrabInteractable stockGrab;
		private Rigidbody stockRb;
		private bool stockWasKinematic;
		private Coroutine returning;

		private Transform ShelfPoint => displayPoint != null ? displayPoint : transform;

		private void Start() {
			if (dubloons == null) {
				dubloons = FindFirstObjectByType<Dubloons>();
				if (dubloons == null && costAmount > 0) {
					Debug.LogError("PurchaseShelf: no Dubloons found in the scene", this);
				}
			}

			Restock();
		}

		private void Restock() {
			if (itemPrefab == null) {
				Debug.LogError("PurchaseShelf: no item prefab assigned", this);
				return;
			}

			Transform point = ShelfPoint;
			GameObject item = Instantiate(itemPrefab, point.position, point.rotation, spawnParent);

			stockGrab = item.GetComponent<XRGrabInteractable>();
			if (stockGrab == null) {
				Debug.LogError("PurchaseShelf: " + itemPrefab.name + " needs an XRGrabInteractable", this);
				return;
			}

			stockRb = item.GetComponent<Rigidbody>();
			stockWasKinematic = stockRb != null && stockRb.isKinematic;

			stockGrab.selectEntered.AddListener(OnItemGrabbed);

			if (priceTag != null) priceTag.Show(BuildPriceText());
		}

		private void OnItemGrabbed(SelectEnterEventArgs args) {
			// grabbed again while it was flying back: stop the return and restore physics first
			CancelReturn();

			if (!TryPay()) {
				args.manager.CancelInteractableSelection(args.interactableObject);
				if (failSound != null) AudioSource.PlayClipAtPoint(failSound, transform.position);
				returning = StartCoroutine(ReturnRoutine(stockGrab.transform, stockRb));
				return;
			}

			stockGrab.selectEntered.RemoveListener(OnItemGrabbed);
			stockGrab = null;
			stockRb = null;
			if (priceTag != null) priceTag.Hide();
			if (paySound != null) AudioSource.PlayClipAtPoint(paySound, transform.position);
			Invoke(nameof(Restock), restockDelay);
			onPurchase.Invoke("Dubloons", costAmount);
		}

		private IEnumerator ReturnRoutine(Transform item, Rigidbody rb) {
			yield return new WaitForSeconds(returnDelay);
			if (item == null) { returning = null; yield break; }

			Transform target = ShelfPoint;

			if (rb != null) {
				// zero velocity BEFORE going kinematic (setting velocity on a kinematic body warns)
				rb.linearVelocity = Vector3.zero;
				rb.angularVelocity = Vector3.zero;
				rb.isKinematic = true;
			}

			while (item != null && (item.position - target.position).sqrMagnitude > 0.0001f) {
				float t = Time.deltaTime * returnSpeed;
				item.position = Vector3.Lerp(item.position, target.position, t);
				item.rotation = Quaternion.Slerp(item.rotation, target.rotation, t);
				yield return null;
			}

			if (item != null) {
				item.SetPositionAndRotation(target.position, target.rotation);
				RestorePhysics();
			}

			returning = null;
			onReturned?.Invoke();
		}

		// stops an in-progress return and gives the item its original physics state back
		private void CancelReturn() {
			if (returning == null) return;
			StopCoroutine(returning);
			returning = null;
			RestorePhysics();
		}

		private void RestorePhysics() {
			if (stockRb == null) return;
			stockRb.isKinematic = stockWasKinematic;
			if (!stockWasKinematic) {
				stockRb.linearVelocity = Vector3.zero;
				stockRb.angularVelocity = Vector3.zero;
			}
		}

		private bool TryPay() {
			if (costAmount <= 0) return true;
			if (dubloons == null) return false;
			if (dubloons.dubloons < costAmount) return false;

			dubloons.Subtract(costAmount);
			return true;
		}

		private string BuildPriceText() {
			if (costAmount <= 0) return "Free";
			return costAmount + " Dubloons";
		}

		private void OnDestroy() {
			if (stockGrab != null) stockGrab.selectEntered.RemoveListener(OnItemGrabbed);
		}
	}
}