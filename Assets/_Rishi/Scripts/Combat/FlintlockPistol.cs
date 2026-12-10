using Shared;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Rishi {
	// A single-shot flintlock. Pull the trigger while holding it to fire a musket ball.
	// Reload is a stat that refills over time; each shot costs one Musket Ball if an ammo resource is set.
	// Started from my MP2 Gun.cs.
	[RequireComponent(typeof(XRGrabInteractable))]
	public class FlintlockPistol : MonoBehaviour {

		[SerializeField] Transform muzzle;
		[SerializeField] MusketBall ballPrefab;
		[SerializeField] float muzzleSpeed = 70f;
		[SerializeField] float damage = 40f;
		[Tooltip("Musket Ball resource. Leave empty for unlimited shots.")]
		[SerializeField] Resource ammo;
		[SerializeField] InstanceStats stats;
		[SerializeField] string reloadStat = "Reload";

		[Header("Feedback")]
		[SerializeField] AudioClip shotSound;
		[SerializeField] AudioClip emptySound;
		[SerializeField] GameObject muzzleFlash;
		[SerializeField] GameObject smoke;
		[SerializeField] float hapticAmplitude = 0.9f;
		[SerializeField] float hapticDuration = 0.15f;

		public UnityEvent onFired = new UnityEvent();

		private XRGrabInteractable grab;

		public Transform Muzzle => muzzle;
		public bool Ready => stats == null || stats.Get(reloadStat) >= stats.GetMax(reloadStat);

		public void Configure(Transform muzzlePoint, MusketBall ball, InstanceStats reload, Resource ammoResource) {
			muzzle = muzzlePoint;
			ballPrefab = ball;
			stats = reload;
			ammo = ammoResource;
		}

		public void SetFeedback(AudioClip shot, AudioClip empty, GameObject flash, GameObject smokePuff) {
			shotSound = shot;
			emptySound = empty;
			muzzleFlash = flash;
			smoke = smokePuff;
		}

		public void SetAmmo(Resource ammoResource) {
			ammo = ammoResource;
		}

		void Awake() {
			grab = GetComponent<XRGrabInteractable>();
			if (stats == null) stats = GetComponent<InstanceStats>();
		}

		void OnEnable() {
			grab.activated.AddListener(OnActivated);
		}

		void OnDisable() {
			grab.activated.RemoveListener(OnActivated);
		}

		private void OnActivated(ActivateEventArgs args) {
			TryFire(args.interactorObject as XRBaseInputInteractor);
		}

		public bool TryFire(XRBaseInputInteractor hand = null) {
			if (muzzle == null || ballPrefab == null) return false;

			if (!Ready) {
				Click();
				Hint.Show("pistol_reload", "Still reloading...", muzzle.position + Vector3.up * 0.15f, 1.5f);
				return false;
			}
			if (ammo != null && !ammo.TrySpend(1f)) {
				Click();
				Hint.Show("pistol_empty", "Out of musket balls!\nPry open driftwood.", muzzle.position + Vector3.up * 0.15f);
				return false;
			}

			if (stats != null) stats.Set(reloadStat, 0f);

			MusketBall ball = Instantiate(ballPrefab, muzzle.position, muzzle.rotation);
			ball.Launch(muzzle.forward * muzzleSpeed, damage, gameObject);

			if (muzzleFlash != null) Destroy(Instantiate(muzzleFlash, muzzle.position, muzzle.rotation), 1f);
			if (smoke != null) Destroy(Instantiate(smoke, muzzle.position, muzzle.rotation), 3f);
			if (shotSound != null) Sfx.Play(shotSound, muzzle.position);
			if (hand != null) hand.SendHapticImpulse(hapticAmplitude, hapticDuration);

			ExplorationEvents.RaiseGunshot(muzzle.position, gameObject);
			onFired.Invoke();
			return true;
		}

		private void Click() {
			if (emptySound != null) Sfx.Play(emptySound, muzzle.position, 0.5f);
		}
	}
}
