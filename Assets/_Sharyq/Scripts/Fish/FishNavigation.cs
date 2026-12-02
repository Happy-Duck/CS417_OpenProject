using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace _Sharyq
{
    public class FishNavigation : MonoBehaviour
    {
        [SerializeField] private float speed = 2f;
        [SerializeField] private float wanderRadius = 8f;
        [SerializeField] private float wanderPause = 1f;
        [SerializeField, Range(0f, 1f)] private float hungerLevel = 0.5f;
        [SerializeField, Range(0f, 15f)] private float smellRange = 8f;

        public float Hunger { get => hungerLevel; set => hungerLevel = Mathf.Clamp01(value); }
        public float Smell  { get => smellRange;  set => smellRange  = Mathf.Clamp(value, 0f, 15f); }
        public Hook HookObj { get; set; }

        private NavMeshAgent navMeshAgent;
        private float baitInterest;
        private float pauseTimer;
        private bool chasingBait;

        private void Awake()
        {
            navMeshAgent = GetComponent<NavMeshAgent>();
            navMeshAgent.speed = speed;
        }

        private void Start() => Wander();

        private bool TryGetRandomNavMeshPosition(float radius, out Vector3 position)
        {
            Vector3 randomPoint = transform.position + Random.insideUnitSphere * radius;
            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, radius, NavMesh.AllAreas))
            {
                position = hit.position;
                return true;
            }
            position = transform.position;
            return false;
        }

        private void Wander()
        {
            if (TryGetRandomNavMeshPosition(wanderRadius, out Vector3 pos))
                navMeshAgent.SetDestination(pos);
        }

        private void Update()
        {
            bool hookInRange = HookObj && !HookObj.Fish && HookObj.CanFishAttach &&
                Vector3.Distance(HookObj.transform.position, transform.position) < smellRange;

            baitInterest += Time.deltaTime * (hookInRange ? (1 + hungerLevel) : -hungerLevel);
            baitInterest = Mathf.Clamp(baitInterest, 0f, 1f);

            if (baitInterest >= 1f && HookObj)
            {
                chasingBait = true;
                navMeshAgent.SetDestination(HookObj.transform.position);
                return;
            }

            if (chasingBait)
            {
                chasingBait = false;
                Wander();
            }

            // Wander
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
    }
}