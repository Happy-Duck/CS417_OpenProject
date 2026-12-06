using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace Rishi {
	// Brains (wander, patrol, flee) derive from this so Creature can switch them off when it dies.
	public abstract class CreatureBrain : MonoBehaviour { }

	// Shared body for villagers and animals: NavMeshAgent movement, animation speed, death and loot.
	[RequireComponent(typeof(NavMeshAgent))]
	public class Creature : MonoBehaviour {

		[SerializeField] Animator animator;
		[SerializeField] ProceduralGait gait;
		[SerializeField] string speedParam = "Speed";
		[SerializeField] float despawnDelay = 4f;
		[SerializeField] AudioClip deathSound;
		[Tooltip("Footsteps, one at random per stride. Heard only within about 15 m, and only when a voice is free.")]
		[SerializeField] AudioClip[] stepSounds;
		[Tooltip("Metres walked per footstep.")]
		[SerializeField] float strideLength = 0.7f;
		[Tooltip("The grass steps are quiet clips already (about 17 dB under the other effects), so full level.")]
		[SerializeField] float stepVolume = 1f;

		const float StepRange = 15f;

		public UnityEvent onDied = new UnityEvent();

		public NavMeshAgent Agent { get; private set; }
		public bool IsDead { get; private set; }
		public Vector3 Home { get; private set; }

		private bool hasSpeed, hasVert, hasDie, hasCrouch, hasTalk;
		private float walked = 0f;

		public void Configure(Animator anim, ProceduralGait proceduralGait, string speedParameter) {
			animator = anim;
			gait = proceduralGait;
			speedParam = speedParameter;
		}

		void Awake() {
			Agent = GetComponent<NavMeshAgent>();
			if (animator == null) animator = GetComponentInChildren<Animator>();
			if (gait == null) gait = GetComponent<ProceduralGait>();
			if (animator != null && animator.runtimeAnimatorController != null) {
				animator.applyRootMotion = false;
				foreach (AnimatorControllerParameter p in animator.parameters) {
					if (p.name == speedParam) hasSpeed = true;
					if (p.name == "Vert") hasVert = true;
					if (p.name == "Die") hasDie = true;
					if (p.name == "Crouch") hasCrouch = true;
					if (p.name == "Talk") hasTalk = true;
				}
			}
		}

		void Start() {
			Home = transform.position;
			// spawned by an island patch: make sure we're standing on that island's NavMesh
			if (!Agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 6f, NavMesh.AllAreas)) {
				Agent.Warp(hit.position);
				Home = hit.position;
			}
		}

		void Update() {
			if (IsDead) return;
			float speed = Agent.enabled ? Agent.velocity.magnitude : 0f;
			if (animator != null) {
				if (hasSpeed) animator.SetFloat(speedParam, speed, 0.1f, Time.deltaTime);
				if (hasVert) {
					// Animals_FREE controllers: Vert = how fast, State = walking (0) or running (1)
					animator.SetFloat("Vert", Mathf.Clamp01(speed / 1.2f));
					animator.SetFloat("State", speed > 2f ? 1f : 0f);
				}
			}
			if (gait != null) gait.Tick(speed);
			if (stepSounds != null && stepSounds.Length > 0) Step(speed);
		}

		// by distance walked, so it works for the animated villagers and the procedurally walking pig alike
		private void Step(float speed) {
			walked += speed * Time.deltaTime;
			if (walked < strideLength) return;
			walked -= strideLength;
			Camera cam = Camera.main;
			if (cam == null || (cam.transform.position - transform.position).sqrMagnitude > StepRange * StepRange) return;
			Sfx.Play(stepSounds, transform.position, stepVolume, true);
		}

		public bool OnNavMesh => Agent != null && Agent.enabled && Agent.isOnNavMesh;

		public void MoveTo(Vector3 target, float speed) {
			if (!OnNavMesh) return;
			Agent.speed = speed;
			Agent.isStopped = false;
			Agent.SetDestination(target);
		}

		public void Stop() {
			if (OnNavMesh) Agent.isStopped = true;
		}

		public bool Arrived(float slack = 0.4f) {
			if (!OnNavMesh) return true;
			return !Agent.pathPending && Agent.remainingDistance <= Agent.stoppingDistance + slack;
		}

		public void SetCrouch(bool crouch) {
			if (hasCrouch) animator.SetBool("Crouch", crouch);
		}

		public void SetTalk(bool talk) {
			if (hasTalk) animator.SetBool("Talk", talk);
		}

		public void FaceTowards(Vector3 point) {
			Vector3 d = point - transform.position;
			d.y = 0f;
			if (d.sqrMagnitude < 0.01f) return;
			transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 6f);
		}

		// hooked to a StatReaction on Health reaching zero
		public void Die() {
			if (IsDead) return;
			IsDead = true;
			foreach (CreatureBrain brain in GetComponents<CreatureBrain>()) brain.enabled = false;
			if (Agent.enabled && Agent.isOnNavMesh) Agent.isStopped = true;
			Agent.enabled = false;

			if (hasDie) animator.SetTrigger("Die");
			else if (gait != null) gait.Topple();
			if (deathSound != null) Sfx.Play(deathSound, transform.position);

			FlagIcon icon = GetComponent<FlagIcon>();
			if (icon != null) icon.Hide();

			LootDropper loot = GetComponent<LootDropper>();
			if (loot != null) loot.Drop();
			ExplorationEvents.RaiseKilled(gameObject);
			onDied.Invoke();

			Despawn despawn = GetComponent<Despawn>();
			if (despawn == null) despawn = gameObject.AddComponent<Despawn>();
			despawn.Configure(despawnDelay, 0.6f);
			despawn.Run();
		}
	}
}
