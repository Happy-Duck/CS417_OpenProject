using Shared;
using UnityEngine;
using UnityEngine.AI;

namespace Dylan
{
    [DefaultExecutionOrder(10)]
    public class ShipControl : MonoBehaviour
    {
        [SerializeField] private SteeringController helm;
        [SerializeField, Min(0f)] private float turnRate = 30f;
        [SerializeField, Min(0f)] private float fullSpeed = 2f;

        [SerializeField] private Stat shipSpeedMult;

        public Vector3 Velocity { get; private set; }
        public float Speed => Velocity.magnitude;
        public bool IsMoving => Speed > 0.01f;

        private Vector3 lastPosition;

        private float baseSpeed;

        private ShipAutopilot autopilot;
        private NavMeshAgent agent;

        void Awake()
        {
            autopilot = GetComponent<ShipAutopilot>();
            agent = GetComponent<NavMeshAgent>();
            baseSpeed = fullSpeed;
            lastPosition = transform.position;
        }

        void OnEnable()
        {
            ModifyShipTopSpeed(shipSpeedMult.Value);
            shipSpeedMult.OnStatChanged += ModifyShipTopSpeed;
        }

        void OnDisable() => shipSpeedMult.OnStatChanged -= ModifyShipTopSpeed;

        private void ModifyShipTopSpeed(float multiplier) => fullSpeed = baseSpeed * multiplier;

        void LateUpdate()
        {
            if (!autopilot.IsAutopilot) MoveManually();

            Velocity = (transform.position - lastPosition) / Time.deltaTime;
            lastPosition = transform.position;
        }

        private void MoveManually()
        {
            if (helm.CurrentMode is SteeringController.Mode.Steering or SteeringController.Mode.HelmBraking)
                transform.Rotate(
                    Vector3.up, helm.SteeringInput * turnRate * Time.deltaTime, Space.World
                );

            float speed = fullSpeed * helm.SpeedPercent / 100f;
            if (speed == 0f || !agent.isOnNavMesh) return;
            Vector3 movement = transform.forward * (speed * Time.deltaTime);
            if (agent.Raycast(agent.nextPosition + movement, out var edge))
                movement = Vector3.ClampMagnitude(movement, edge.distance);
            agent.Move(movement);
        }
    }
}
