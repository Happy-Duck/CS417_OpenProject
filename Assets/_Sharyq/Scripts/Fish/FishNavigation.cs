using System.Collections;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace _Sharyq
{
    public class FishNavigation : MonoBehaviour
    {
        [SerializeField] private float speed = 2f;
        [SerializeField] private float wanderRadius = 8f;
        [SerializeField] private float wanderPause = 1f;
        [SerializeField] private float biteDistance = 0.75f;
        [SerializeField, Range(0f, 1f)] private float hungerLevel = 0.5f;
        [SerializeField, Range(0f, 15f)] private float smellRange = 8f;

        [Header("Effects")]
        [SerializeField] private ParticleSystem catchTrail;

        [Header("Audio")]
        [SerializeField] private AudioSource swimSource;
        [SerializeField] private AudioClip swimClip;
        [SerializeField, Range(0f, 1f)] private float swimVolume = 0.6f;

        public float Hunger { get => hungerLevel; set => hungerLevel = Mathf.Clamp01(value); }
        public float Smell { get => smellRange; set => smellRange = Mathf.Clamp(value, 0f, 15f); }
        public Hook HookObj { get; set; }
        // where the fish's NavMesh lies vs where the fishing game is now (it rides the ship); null = no mapping
        public FishSpawner Spawner { get; set; }
        public bool IsHooked => isHooked;

        private NavMeshAgent navMeshAgent;
        private XRGrabInteractable grab;
        private Rigidbody fishRb;
        private float baitInterest;
        private float pauseTimer;
        private bool chasingBait;
        private bool isHooked;
        private bool isCaught;

        private bool HookAvailable => HookObj && HookObj.CanFishAttach && !HookObj.Fish;
        private bool Mapped => Spawner != null && navMeshAgent != null && navMeshAgent.enabled;
        // the fish's position on its NavMesh
        private Vector3 SwimPosition => Mapped ? navMeshAgent.nextPosition : transform.position;
        private Vector3 ToPond(Vector3 world) => Mapped ? Spawner.ToPond(world) : world;
        private Quaternion pondRotation = Quaternion.identity;
        // only this fish's own NavMesh (the sea and the islands have NavMeshes of their own)
        private NavMeshQueryFilter Filter => new NavMeshQueryFilter { agentTypeID = navMeshAgent.agentTypeID, areaMask = NavMesh.AllAreas };

        private void Awake()
        {
            navMeshAgent = GetComponent<NavMeshAgent>();
            navMeshAgent.speed = speed;
            fishRb = GetComponent<Rigidbody>();
            grab = GetComponent<XRGrabInteractable>();
            if (grab != null)
            {
                grab.enabled = false;
                grab.selectEntered.AddListener(OnGrabbed);
                grab.selectExited.AddListener(OnReleased);
            }

            if (catchTrail != null)
                catchTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            if (swimSource == null) swimSource = GetComponent<AudioSource>();
        }

        private void OnDestroy()
        {
            if (grab == null) return;
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnReleased);
        }

        private void Start()
        {
            if (HookObj == null) HookObj = FindAnyObjectByType<Hook>();
            if (Mapped)
            {
                // spawned just off the pond: onto its nearest edge, else it can't swim at all
                if (!navMeshAgent.isOnNavMesh)
                {
                    if (NavMesh.SamplePosition(transform.position, out NavMeshHit near, 8f, Filter)) navMeshAgent.Warp(near.position);
                    else { Destroy(gameObject); return; }
                }
                // the agent swims on the NavMesh; LateUpdate draws it where the fishing game is now
                navMeshAgent.updatePosition = false;
                navMeshAgent.updateRotation = false;
            }
            Wander();
        }

        private void Update()
        {
            if (isHooked) return;

            bool hookInRange = HookAvailable &&
                Vector3.Distance(ToPond(HookObj.transform.position), SwimPosition) < smellRange;

            baitInterest += Time.deltaTime * (hookInRange ? (1 + hungerLevel) : -hungerLevel);
            baitInterest = Mathf.Clamp(baitInterest, 0f, 1f);

            if (baitInterest >= 1f && HookAvailable)
            {
                chasingBait = true;
                Vector3 target = ToPond(HookObj.transform.position);
                navMeshAgent.SetDestination(target);

                Vector3 delta = target - SwimPosition;
                delta.y = 0f;
                if (delta.magnitude <= biteDistance)
                    HookObj.TryBite(this);
                return;
            }

            if (chasingBait)
            {
                chasingBait = false;
                Wander();
            }

            if (!navMeshAgent.pathPending && navMeshAgent.remainingDistance <= navMeshAgent.stoppingDistance + 0.1f)
            {
                pauseTimer += Time.deltaTime;
                if (pauseTimer >= wanderPause)
                {
                    pauseTimer = 0f;
                    Wander();
                }
            }
        }

        private bool TryGetRandomNavMeshPosition(float radius, out Vector3 position)
        {
            Vector3 randomPoint = SwimPosition + Random.insideUnitSphere * radius;
            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, radius, Filter))
            {
                position = hit.position;
                return true;
            }
            position = SwimPosition;
            return false;
        }

        private void LateUpdate()
        {
            if (isHooked || !Mapped || !navMeshAgent.isOnNavMesh) return;
            Vector3 velocity = navMeshAgent.velocity;
            velocity.y = 0f;
            if (velocity.sqrMagnitude > 0.0001f) pondRotation = Quaternion.LookRotation(velocity);
            transform.SetPositionAndRotation(Spawner.ToWorld(navMeshAgent.nextPosition), Spawner.RotationToWorld * pondRotation);
        }

        private void Wander()
        {
            if (TryGetRandomNavMeshPosition(wanderRadius, out Vector3 pos))
                navMeshAgent.SetDestination(pos);
        }

        public void OnCaught()
        {
            if (!isHooked || isCaught) return;
            isCaught = true;

            if (catchTrail != null)
                catchTrail.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            StopSwimSound();

            if (fishRb != null)
                fishRb.isKinematic = true;

            if (grab != null)
                grab.enabled = true;
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            transform.SetParent(null, true);
        }

        private void OnReleased(SelectExitEventArgs args)
        {
            StartCoroutine(EnablePhysicsNextFrame());
        }

        private IEnumerator EnablePhysicsNextFrame()
        {
            yield return null;
            if (fishRb != null && transform.parent == null)
                fishRb.isKinematic = false;
        }

        public void OnHooked(Transform hook)
        {
            isHooked = true;
            chasingBait = false;

            navMeshAgent.enabled = false;
            if (fishRb != null)
                fishRb.isKinematic = true;

            transform.SetParent(hook, true);
            transform.position = hook.position;

            if (catchTrail != null)
                catchTrail.Play(true);

            PlaySwimSound();
        }

        private void PlaySwimSound()
        {
            if (swimSource == null || swimClip == null) return;

            swimSource.clip = swimClip;
            swimSource.loop = true;
            swimSource.volume = swimVolume;
            swimSource.pitch = 1f + Random.Range(-0.05f, 0.05f);
            swimSource.Play();
        }

        private void StopSwimSound()
        {
            if (swimSource != null && swimSource.isPlaying)
                swimSource.Stop();
        }
    }
}