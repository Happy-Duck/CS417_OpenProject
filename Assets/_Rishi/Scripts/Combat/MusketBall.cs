using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace Rishi {
	// A fired lead ball. It's a real Rigidbody (so firing spawns physics copies), but hits are found by
	// raycasting along each physics step, because a ball this fast skips straight through thin colliders.
	[RequireComponent(typeof(Rigidbody))]
	public class MusketBall : MonoBehaviour {

		[SerializeField] float lifetime = 4f;
		[Tooltip("Extra downward pull (m/s^2). Less than real gravity so aiming in VR feels fair.")]
		[SerializeField] float drop = 3f;
		[SerializeField] float pushImpulse = 4f;
		[SerializeField] GameObject impactEffect;
		[SerializeField] AudioClip impactSound;

		public Vector3 Origin { get; private set; }
		public GameObject Shooter { get; private set; }
		public float Damage { get; private set; }
		public float DistanceTravelled => Vector3.Distance(Origin, transform.position);

		private Rigidbody rb;
		private bool done = false;
		private readonly List<Transform> ignore = new List<Transform>();
		private static XROrigin player;

		public void SetEffects(GameObject impact, AudioClip sound) {
			impactEffect = impact;
			impactSound = sound;
		}

		void Awake() {
			rb = GetComponent<Rigidbody>();
			rb.useGravity = false;
			rb.interpolation = RigidbodyInterpolation.Interpolate;
		}

		public void Launch(Vector3 velocity, float damage, GameObject shooter) {
			Origin = transform.position;
			Shooter = shooter;
			Damage = damage;
			if (shooter != null) ignore.Add(shooter.transform);
			if (player == null) player = FindAnyObjectByType<XROrigin>();
			if (player != null) ignore.Add(player.transform);
			rb.linearVelocity = velocity;
			Destroy(gameObject, lifetime);
		}

		void FixedUpdate() {
			if (done) return;
			rb.AddForce(Vector3.down * drop, ForceMode.Acceleration);

			Vector3 step = rb.linearVelocity * Time.fixedDeltaTime;
			float dist = step.magnitude;
			if (dist < 0.0001f) return;
			Vector3 dir = step / dist;

			RaycastHit[] hits = Physics.RaycastAll(rb.position, dir, dist, ~0, QueryTriggerInteraction.Ignore);
			System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
			foreach (RaycastHit hit in hits) {
				if (IsIgnored(hit.collider.transform)) continue;
				Impact(hit, dir);
				return;
			}
		}

		private bool IsIgnored(Transform t) {
			foreach (Transform root in ignore) {
				if (root != null && t.IsChildOf(root)) return true;
			}
			return false;
		}

		private void Impact(RaycastHit hit, Vector3 dir) {
			done = true;
			transform.position = hit.point;

			Hittable target = Hittable.FindFrom(hit.collider);
			if (target != null) target.TakeHit(Damage, hit.point, dir, gameObject);

			Rigidbody other = hit.rigidbody;
			if (other != null && !other.isKinematic) other.AddForceAtPosition(dir * pushImpulse, hit.point, ForceMode.Impulse);

			if (impactEffect != null) Destroy(Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal)), 3f);
			if (impactSound != null) Sfx.Play(impactSound, hit.point, 0.6f);
			Destroy(gameObject);
		}
	}
}
