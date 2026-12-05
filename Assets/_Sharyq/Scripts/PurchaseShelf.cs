using Shared;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace _Sharyq {
	public class PurchaseShelf : MonoBehaviour {
		// passes the name of the resource that was paid and the amount
		public UnityEvent<string, int> onPurchase;
		[SerializeField] private GameObject itemPrefab;
		[SerializeField] private Transform displayPoint;
		[SerializeField] private Transform spawnParent;
		[SerializeField] private float restockDelay = 1f;

		[SerializeField] private Resource costResource;
		[SerializeField] private int costAmount = 0;

		[SerializeField] AudioClip paySound;
		[SerializeField] AudioClip failSound;

		// optional price label shown while an item is on the shelf
		[SerializeField] private PriceTag priceTag;

		private XRGrabInteractable stockGrab;

		private void Start() {
			Restock();
		}

		private void Restock() {
			if (itemPrefab == null) {
				Debug.LogError("PurchaseShelf: no item prefab assigned", this);
				return;
			}

			Transform point = displayPoint;
			if (point == null) point = transform;

			GameObject item = Instantiate(itemPrefab, point.position, point.rotation, spawnParent);

			stockGrab = item.GetComponent<XRGrabInteractable>();
			if (stockGrab == null) {
				Debug.LogError("PurchaseShelf: " + itemPrefab.name + " needs an XRGrabInteractable", this);
				return;
			}
			stockGrab.selectEntered.AddListener(OnItemGrabbed);

			if (priceTag != null) priceTag.Show(BuildPriceText());
		}

		private void OnItemGrabbed(SelectEnterEventArgs args) {
			if (!TryPay()) {
				args.manager.CancelInteractableSelection(args.interactableObject);
				if (failSound != null) AudioSource.PlayClipAtPoint(failSound, transform.position);
				return;
			}

			stockGrab.selectEntered.RemoveListener(OnItemGrabbed);
			stockGrab = null;
			if (priceTag != null) priceTag.Hide();
			if (paySound != null) AudioSource.PlayClipAtPoint(paySound, transform.position);
			Invoke(nameof(Restock), restockDelay);
			onPurchase.Invoke(costResource != null ? costResource.name : "", costAmount);
		}

		private bool TryPay() {
			if (costResource == null || costAmount <= 0) return true;
			return costResource.TrySpend(costAmount);
		}

		private string BuildPriceText() {
			if (costResource == null || costAmount <= 0) return "Free";
			if (costResource.name == "Dollar") return "$" + costAmount;
			return costAmount + " " + costResource.name;
		}

		private void OnDestroy() {
			if (stockGrab != null) stockGrab.selectEntered.RemoveListener(OnItemGrabbed);
		}
	}
}