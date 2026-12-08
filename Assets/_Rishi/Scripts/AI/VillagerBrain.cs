using UnityEngine;
using UnityEngine.AI;

namespace Rishi {
	// A villager walks its route around the village until the player's behavior throws a flag:
	//   Aware       - has seen the player: keeps them in sight from a few meters away
	//   Questioning - the player walked into this villager's home: walks up and confronts them
	//   Panicking   - heard a gunshot it didn't see: ducks and stays put
	//   Fleeing     - saw someone get shot: runs away from the shooter
	// Each flag shows an icon over the villager's head and plays a cue.
	[RequireComponent(typeof(Creature))]
	public class VillagerBrain : CreatureBrain {

		public enum Flag { Calm, Aware, Questioning, Panicking, Fleeing }

		[SerializeField] WaypointRoute route;
		[SerializeField] float walkSpeed = 1.3f;
		[SerializeField] float runSpeed = 4.2f;
		[SerializeField] float sightRange = 15f;
		[SerializeField] float sightAngle = 75f;
		[SerializeField] float hearingRange = 30f;
		[SerializeField] float watchMin = 3.5f;
		[SerializeField] float watchMax = 8f;
		[SerializeField] float panicTime = 6f;
		[SerializeField] float fleeTime = 10f;
		[SerializeField] AudioClip alertSound;

		public static event System.Action<VillagerBrain, Flag> AnyFlagChanged;

		public Flag Current { get; private set; } = Flag.Calm;
		public VillagerHome Home => home;

		private Creature creature;
		private InstanceStats stats;
		private FlagIcon icon;
		private Transform player;
		private VillagerHome home;
		private int waypoint;
		private float waitUntil;
		private float panicUntil;
		private float fleeUntil;
		private Vector3 threat;
		private float nextRepath;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() {
			AnyFlagChanged = null;
		}

		void Awake() {
			creature = GetComponent<Creature>();
			stats = GetComponent<InstanceStats>();
			icon = GetComponent<FlagIcon>();
		}

		void Start() {
			// the route and huts belong to the village patch we were spawned in
			PatchInfo patch = GetComponentInParent<PatchInfo>();
			if (route == null && patch != null) route = patch.GetComponentInChildren<WaypointRoute>();
			home = VillagerHome.Nearest(transform.position, 15f);
			if (route != null) waypoint = route.Nearest(transform.position);
		}

		void OnEnable() {
			ExplorationEvents.Gunshot += HandleGunshot;
			ExplorationEvents.Hit += HandleHit;
			ExplorationEvents.Killed += HandleKilled;
			ExplorationEvents.Collected += HandleCollected;
		}

		void OnDisable() {
			ExplorationEvents.Gunshot -= HandleGunshot;
			ExplorationEvents.Hit -= HandleHit;
			ExplorationEvents.Killed -= HandleKilled;
			ExplorationEvents.Collected -= HandleCollected;
		}

		// ---------- senses ----------
		private Vector3 Eye => transform.position + Vector3.up * 1.6f;

		public bool CanSee(Vector3 point) {
			Vector3 to = point - Eye;
			float dist = to.magnitude;
			if (dist > sightRange) return false;
			Vector3 flat = new Vector3(to.x, 0f, to.z);
			if (flat.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, flat) > sightAngle) return false;
			// something solid in between (a hut, a wreck) blocks the view
			if (Physics.Raycast(Eye, to / dist, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore)) {
				if (hit.distance < dist - 0.8f && !hit.transform.IsChildOf(transform)) return false;
			}
			return true;
		}

		private bool PlayerVisible => player != null && CanSee(player.position);

		private void HandleGunshot(Vector3 position, GameObject shooter) {
			if (creature.IsDead || Vector3.Distance(position, transform.position) > hearingRange) return;
			if (CanSee(position)) {
				// saw the shooter: definitely keeping an eye on them now
				if (stats != null) stats.Set("Awareness", 100f);
			} else {
				panicUntil = Time.time + panicTime;
			}
		}

		private void HandleHit(GameObject victim, GameObject source, float damage, Vector3 point) {
			WitnessShooting(victim);
		}

		private void HandleKilled(GameObject victim, PropKind kind) {
			WitnessShooting(victim);
		}

		private void WitnessShooting(GameObject victim) {
			if (creature.IsDead || victim == null || victim.GetComponent<Creature>() == null) return;
			if (victim != gameObject && !CanSee(victim.transform.position + Vector3.up)) return;
			threat = player != null ? player.position : victim.transform.position;
			fleeUntil = Time.time + fleeTime;
		}

		private void HandleCollected(Shared.Resource resource, float amount, Vector3 position, bool stolen) {
			if (!stolen || creature.IsDead || !CanSee(position)) return;
			if (stats != null) stats.Set("Awareness", 100f);
		}

		// ---------- flags ----------
		void Update() {
			if (creature.IsDead) return;
			if (player == null && Camera.main != null) player = Camera.main.transform;

			bool seesPlayer = PlayerVisible;
			if (stats != null) {
				if (seesPlayer) stats.Change("Awareness", 80f * Time.deltaTime);
				if (home != null && player != null && home.Contains(player.position)) stats.Change("Suspicion", 60f * Time.deltaTime);
			}
			float awareness = stats != null ? stats.Get("Awareness") : 0f;
			float suspicion = stats != null ? stats.Get("Suspicion") : 0f;
			bool playerHome = home != null && player != null && home.Contains(player.position);

			Flag next;
			if (Time.time < fleeUntil) next = Flag.Fleeing;
			else if (Time.time < panicUntil) next = Flag.Panicking;
			else if (playerHome && suspicion >= 50f) next = Flag.Questioning;
			else if (awareness >= 60f || (Current == Flag.Aware && awareness > 15f)) next = Flag.Aware;
			else next = Flag.Calm;
			SetFlag(next);

			if (!creature.OnNavMesh) return;
			switch (Current) {
				case Flag.Calm: Patrol(); break;
				case Flag.Aware: Watch(seesPlayer); break;
				case Flag.Questioning: Confront(); break;
				case Flag.Panicking: creature.Stop(); break;
				case Flag.Fleeing: Flee(); break;
			}
		}

		private void SetFlag(Flag flag) {
			if (flag == Current) return;
			Flag old = Current;
			Current = flag;
			creature.SetCrouch(flag == Flag.Panicking);
			creature.SetTalk(false);
			if (old == Flag.Panicking || old == Flag.Questioning) creature.Stop();

			if (icon != null) {
				switch (flag) {
					case Flag.Aware: icon.Show("?", new Color(1f, 1f, 0.6f)); break;
					case Flag.Questioning: icon.Show("?!", IslandText.Accent); break;
					case Flag.Panicking: icon.Show("!!", IslandText.WarningAccent); break;
					case Flag.Fleeing: icon.Show("!", new Color(1f, 0.15f, 0.1f)); break;
					default: icon.Hide(); break;
				}
			}
			if (flag != Flag.Calm && alertSound != null) Sfx.Play(alertSound, transform.position, 0.7f);
			AnyFlagChanged?.Invoke(this, flag);
		}

		// ---------- behaviors ----------
		private void Patrol() {
			if (route == null || route.Count == 0 || !creature.Arrived()) return;
			if (waitUntil <= 0f) {
				waitUntil = Time.time + Random.Range(1f, 3f);
				return;
			}
			if (Time.time < waitUntil) return;
			waitUntil = 0f;
			waypoint = route.Next(waypoint);
			creature.MoveTo(route.Point(waypoint), walkSpeed);
		}

		// stay within eyesight of the player: close in if we lose them, back off if they get too close
		private void Watch(bool seesPlayer) {
			if (player == null) return;
			Vector3 flat = player.position - transform.position;
			flat.y = 0f;
			float d = flat.magnitude;
			if (Time.time < nextRepath) {
				if (d >= watchMin && d <= watchMax && seesPlayer) creature.FaceTowards(player.position);
				return;
			}
			nextRepath = Time.time + 0.5f;
			Vector3 dir = d > 0.01f ? flat / d : transform.forward;
			if (!seesPlayer || d > watchMax) {
				creature.MoveTo(player.position - dir * (watchMin + 1.5f), walkSpeed * 1.4f);
			} else if (d < watchMin) {
				creature.MoveTo(transform.position - dir * 2.5f, walkSpeed);
			} else {
				creature.Stop();
			}
		}

		private void Confront() {
			if (player == null) return;
			Vector3 flat = player.position - transform.position;
			flat.y = 0f;
			if (flat.magnitude > 1.7f) {
				if (Time.time >= nextRepath) {
					nextRepath = Time.time + 0.4f;
					creature.MoveTo(player.position - flat.normalized * 1.3f, walkSpeed * 1.5f);
				}
			} else {
				creature.Stop();
				creature.FaceTowards(player.position);
				creature.SetTalk(true);
			}
		}

		private void Flee() {
			if (Time.time < nextRepath) return;
			nextRepath = Time.time + 1.2f;
			Vector3 away = transform.position - threat;
			away.y = 0f;
			if (away.sqrMagnitude < 0.01f) away = -transform.forward;
			for (int i = 0; i < 6; i++) {
				// try straight away first, then fan out if that's blocked
				Vector3 dir = Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * i * 25f, 0f) * away.normalized;
				Vector3 target = transform.position + dir * 12f;
				if (NavMesh.SamplePosition(target, out NavMeshHit hit, 4f, NavMesh.AllAreas)) {
					creature.MoveTo(hit.position, runSpeed);
					return;
				}
			}
		}
	}
}
