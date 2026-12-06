using UnityEngine;
using UnityEngine.AI;

namespace Rishi {
	// Farm animals: idle, wander around home, and bolt away when scared.
	// Fear rises when the player gets close, on nearby gunshots and when hit, and drains away over time.
	// Wander loop started from my MP2 ChickenWander.
	[RequireComponent(typeof(Creature))]
	public class AnimalBrain : CreatureBrain {

		[SerializeField] float wanderRadius = 4f;
		[SerializeField] Vector2 idleTime = new Vector2(2f, 6f);
		[SerializeField] float walkSpeed = 0.8f;
		[SerializeField] float runSpeed = 3.2f;
		[SerializeField] float personalSpace = 3f;
		[SerializeField] float hearing = 20f;
		[SerializeField] AudioClip idleSound;

		private Creature creature;
		private InstanceStats stats;
		private FlagIcon icon;
		private Transform player;
		private float idleUntil;
		private bool spooked;
		private float nextFleeRepath;

		void Awake() {
			creature = GetComponent<Creature>();
			stats = GetComponent<InstanceStats>();
			icon = GetComponent<FlagIcon>();
		}

		void OnEnable() {
			ExplorationEvents.Gunshot += HandleGunshot;
			ExplorationEvents.Hit += HandleHit;
		}

		void OnDisable() {
			ExplorationEvents.Gunshot -= HandleGunshot;
			ExplorationEvents.Hit -= HandleHit;
		}

		private void HandleGunshot(Vector3 position, GameObject shooter) {
			if (Vector3.Distance(position, transform.position) <= hearing) Scare(70f);
		}

		private void HandleHit(GameObject victim, GameObject source, float damage, Vector3 point) {
			if (victim == gameObject) Scare(100f);
		}

		private void Scare(float amount) {
			if (stats != null && stats.Has("Fear")) stats.Change("Fear", amount);
		}

		void Update() {
			if (creature.IsDead || !creature.OnNavMesh) return;
			if (player == null && Camera.main != null) player = Camera.main.transform;

			// the player crowding us fills Fear up
			if (player != null && stats != null && stats.Has("Fear")) {
				Vector3 d = player.position - transform.position;
				d.y = 0f;
				if (d.magnitude < personalSpace) stats.Change("Fear", 45f * Time.deltaTime);
			}

			float fear = stats != null && stats.Has("Fear") ? stats.Get("Fear") : 0f;
			bool nowSpooked = fear >= 50f || (spooked && fear > 15f);
			if (nowSpooked != spooked) {
				spooked = nowSpooked;
				if (icon != null) {
					if (spooked) icon.Show("!", IslandText.WarningAccent);
					else icon.Hide();
				}
			}

			if (spooked) Flee();
			else Wander();
		}

		private void Wander() {
			if (!creature.Arrived()) return;
			if (idleUntil <= 0f) {
				idleUntil = Time.time + Random.Range(idleTime.x, idleTime.y);
				if (idleSound != null && Random.value < 0.3f) Sfx.Play(idleSound, transform.position, 0.5f);
				return;
			}
			if (Time.time < idleUntil) return;
			idleUntil = 0f;
			Vector2 r = Random.insideUnitCircle * wanderRadius;
			Vector3 target = creature.Home + new Vector3(r.x, 0f, r.y);
			if (NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, NavMesh.AllAreas)) creature.MoveTo(hit.position, walkSpeed);
		}

		private void Flee() {
			if (Time.time < nextFleeRepath) return;
			nextFleeRepath = Time.time + 1f;
			Vector3 from = player != null ? player.position : transform.position - transform.forward;
			Vector3 away = transform.position - from;
			away.y = 0f;
			if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
			away.y = 0f;
			Vector3 target = transform.position + away.normalized * 8f;
			if (NavMesh.SamplePosition(target, out NavMeshHit hit, 4f, NavMesh.AllAreas)) creature.MoveTo(hit.position, runSpeed);
		}
	}
}
