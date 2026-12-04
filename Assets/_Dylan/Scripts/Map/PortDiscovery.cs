using System.Collections.Generic;
using UnityEngine;

namespace Dylan
{
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class PortDiscovery : MonoBehaviour
    {
        private static readonly HashSet<(string Scene, int Number)> discoveredPorts = new();

        [SerializeField] private BoxCollider boatHull;
        [SerializeField] private Transform berth;
        [SerializeField] private SailingEvents sailingEvents;

        private (string Scene, int Number) portId;
        private ShipAutopilot ship;

        internal bool IsDiscovered => discoveredPorts.Contains(portId);
        internal Transform Berth => berth ? berth : transform;

        internal void AssignId(int number) => portId = (gameObject.scene.path, number);

        void Awake() => ship = boatHull.GetComponentInParent<ShipAutopilot>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetDiscoveries() => discoveredPorts.Clear();

        void OnTriggerEnter(Collider other)
        {
            if (other == boatHull && ship.IsManualSailing && portId.Number > 0
                && discoveredPorts.Add(portId))
                sailingEvents.OnPortDiscovered.Invoke(this);
        }
    }
}
