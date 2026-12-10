using Shared;
using UnityEngine;
using UnityEngine.AI;

namespace Dylan
{
    [RequireComponent(typeof(NavMeshAgent), typeof(ShipControl))]
    [DefaultExecutionOrder(5)]
    public class ShipAutopilot : MonoBehaviour
    {
        private const float StoppedSpeed = 0.05f;

        private enum Mode { Manual, Navigating, Braking }

        [SerializeField] private Stat shipSpeed;
        [SerializeField] private Stat shipSpeedMult;

        private float baseAgentSpeed;

        private NavMeshAgent agent;
        private Mode mode;
        private Vector3 brakingVelocity;

        public Transform ActivePort { get; private set; }
        internal bool IsAutopilot => mode != Mode.Manual;
        internal bool IsManualSailing => mode == Mode.Manual && shipSpeed.Value != 0f;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.updateRotation = false;
            baseAgentSpeed = agent.speed;
        }

        private void OnEnable()
        {
            ModifyShipTopSpeed(shipSpeedMult.Value);
            shipSpeedMult.OnStatChanged += ModifyShipTopSpeed;
        }

        private void ModifyShipTopSpeed(float multiplier) => agent.speed = baseAgentSpeed * multiplier;

        internal void SelectPort(PortDiscovery port)
        {
            if (!port.IsDiscovered) return;

            if (port.transform == ActivePort)
            {
                CancelAutopilot();
                return;
            }

            var route = new NavMeshPath();
            if (!agent.isOnNavMesh || !agent.CalculatePath(port.Berth.position, route)
                || route.status != NavMeshPathStatus.PathComplete || !agent.SetPath(route)) return;

            mode = Mode.Navigating;
            agent.updateRotation = true;
            ActivePort = port.transform;
            shipSpeed.SetValue(0f);
        }

        public void CancelAutopilot()
        {
            if (mode != Mode.Navigating) return;

            if (agent.isOnNavMesh)
            {
                brakingVelocity = agent.velocity;
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }
            agent.updateRotation = false;
            mode = Mode.Braking;
            ActivePort = null;
        }

        internal void TakeManualControl()
        {
            if (mode == Mode.Braking) ReleaseShip();
        }

        void Update()
        {
            if (!IsAutopilot) return;
            if (!agent.isOnNavMesh)
            {
                ReleaseShip();
                return;
            }

            if (mode == Mode.Braking)
            {
                brakingVelocity = Vector3.MoveTowards(brakingVelocity, Vector3.zero,
                    agent.acceleration * Time.deltaTime);
                agent.Move(brakingVelocity * Time.deltaTime);
                if (brakingVelocity == Vector3.zero) ReleaseShip();
                return;
            }

            if (agent.pathPending) return;
            if (!agent.hasPath)
            {
                ReleaseShip();
                return;
            }

            if (agent.velocity.sqrMagnitude <= StoppedSpeed * StoppedSpeed
                && agent.remainingDistance <= agent.stoppingDistance + 0.01f)
                ReleaseShip();
        }

        void OnDisable()
        {
            shipSpeedMult.OnStatChanged -= ModifyShipTopSpeed;
            if (IsAutopilot) ReleaseShip();
        }

        private void ReleaseShip()
        {
            if (agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }
            agent.updateRotation = false;
            mode = Mode.Manual;
            ActivePort = null;
        }
    }
}
