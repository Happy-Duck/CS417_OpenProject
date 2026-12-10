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

        // Added by Osmond for speed upgrade purposes
        [SerializeField] private Stat shipSpeedMult;

        private float baseSpeed;

        private ShipAutopilot autopilot;
        private NavMeshAgent agent;
        private Vector3 previousPosition;

        void Awake()
        {
            autopilot = GetComponent<ShipAutopilot>();
            agent = GetComponent<NavMeshAgent>();
            baseSpeed = fullSpeed;
        }

        void OnEnable()
        {
            previousPosition = transform.position;
            shipSpeedMult.OnStatChanged += ModifyShipTopSpeed;
        }

        private void ModifyShipTopSpeed(float obj)
        {
            fullSpeed = baseSpeed * shipSpeedMult.Value;
        }

        void LateUpdate()
        {
            if (!autopilot.IsAutopilot) MoveManually();

            Vector3 position = transform.position;
            Vector3 movement = position - previousPosition;
            movement.y = 0f;
            SailingAchievements.RecordDistance(movement.magnitude);
            previousPosition = position;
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
