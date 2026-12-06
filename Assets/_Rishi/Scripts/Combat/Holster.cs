using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Rishi {
	// A hip holster that follows the player's body. Gear dropped anywhere (or into the sea) flies back into it,
	// so the pistol never gets lost. Return idea from my ISSI returnToInitialPosition.
	// Gear can be held back until a threshold unlocks it (the blacklight lantern arrives with the shipwrecks);
	// it then appears in the holster with a sparkle and a chime.
	// Runs after Dylan's ShipControl (order 10) moves the ship in LateUpdate, so the belt keeps up with a sailing rig.
	[DefaultExecutionOrder(20)]
	public class Holster : MonoBehaviour {

		[SerializeField] GearSocket socket;
		[SerializeField] XRGrabInteractable gear;
		[Tooltip("Hip position relative to the head, in the head's facing direction.")]
		[SerializeField] Vector3 hipOffset = new Vector3(0.22f, -0.6f, 0.05f);
		[SerializeField] float returnDelay = 2.5f;
		[Tooltip("Empty = on the belt from the start. Otherwise the gear shows up when this unlocks (e.g. wreck_isles).")]
		[SerializeField] string unlockId;
		[SerializeField] GameObject arriveEffect;
		[SerializeField] AudioClip arriveSound;
		[Tooltip("Plays at the belt when dropped gear flies back into it.")]
		[SerializeField] AudioClip returnSound;

		private Transform head;
		private float looseTime = 0f;
		private Collider[] gearColliders;

		private bool GearReady => gear != null && gear.gameObject.activeInHierarchy;

		public void Configure(GearSocket gearSocket, XRGrabInteractable item) {
			socket = gearSocket;
			gear = item;
		}

		public void SetUnlock(string id, GameObject effect, AudioClip sound) {
			unlockId = id;
			arriveEffect = effect;
			arriveSound = sound;
		}

		void Awake() {
			// not earned yet: keep it off the belt (and out of XRI) until its unlock comes through
			if (gear != null && !Unlocks.IsUnlocked(unlockId)) gear.gameObject.SetActive(false);
		}

		void OnEnable() {
			Unlocks.Unlocked += HandleUnlocked;
		}

		void OnDisable() {
			Unlocks.Unlocked -= HandleUnlocked;
		}

		void Start() {
			if (socket != null && GearReady) socket.startingSelectedInteractable = gear;
		}

		private void HandleUnlocked(string id) {
			if (id != unlockId || gear == null || gear.gameObject.activeSelf) return;
			gear.gameObject.SetActive(true);
			ReturnNow();
			if (arriveEffect != null) Destroy(Instantiate(arriveEffect, socket != null ? socket.transform.position : transform.position, Quaternion.identity), 3f);
			if (arriveSound != null) Sfx.Play(arriveSound, transform.position, 0.8f, 0f);
		}

		void LateUpdate() {
			if (head == null) {
				if (Camera.main == null) return;
				head = Camera.main.transform;
			}
			Vector3 flatForward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
			if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.ProjectOnPlane(head.up, Vector3.up);
			Quaternion yaw = Quaternion.LookRotation(flatForward.normalized, Vector3.up);
			transform.SetPositionAndRotation(head.position + yaw * hipOffset, yaw);

			if (!GearReady) return;
			KeepOffBody();
			// held by a hand or sitting in the holster: fine
			if (gear.isSelected) {
				looseTime = 0f;
				return;
			}
			looseTime += Time.deltaTime;
			// dropped for a while, or fell in the sea: bring it back
			if (looseTime > returnDelay || gear.transform.position.y < WaterLevel.Y - 0.5f) {
				ReturnNow();
				// a click home, so the player hears where it went
				if (returnSound != null && gear.isSelected) Sfx.Play(returnSound, transform.position, 0.8f);
			}
		}

		// The belt sits inside the player's body capsule, and XRI only stops gear bumping the body while a hand holds it,
		// so the belt used to block walking. Physics ignores gear vs body for good instead. Unity forgets that pairing
		// when a collider switches off and on (the lantern arriving), so it's checked every frame (a handful of colliders).
		private void KeepOffBody() {
			CharacterController body = PlayerRig.Body;
			if (body == null || !body.enabled) return;
			if (gearColliders == null) gearColliders = gear.GetComponentsInChildren<Collider>(true);
			foreach (Collider col in gearColliders) {
				if (col == null || col.isTrigger || !col.enabled || !col.gameObject.activeInHierarchy) continue;
				if (!Physics.GetIgnoreCollision(col, body)) Physics.IgnoreCollision(col, body, true);
			}
		}

		public void ReturnNow() {
			looseTime = 0f;
			if (!GearReady || socket == null || gear.isSelected) return;
			gear.transform.SetPositionAndRotation(socket.attachTransform.position, socket.attachTransform.rotation);
			Rigidbody rb = gear.GetComponent<Rigidbody>();
			if (rb != null) {
				rb.linearVelocity = Vector3.zero;
				rb.angularVelocity = Vector3.zero;
			}
			socket.interactionManager.SelectEnter((IXRSelectInteractor)socket, (IXRSelectInteractable)gear);
		}
	}
}
