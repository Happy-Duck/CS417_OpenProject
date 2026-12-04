using UnityEngine;
using UnityEngine.Events;
using StationMode = Dylan.SteeringController.Mode;

namespace Dylan
{
    [CreateAssetMenu(fileName = "Sailing Events", menuName = "Events/Sailing Events")]
    public sealed class SailingEvents : ScriptableObject
    {
        [SerializeField] private UnityEvent<PortDiscovery> portDiscovered = new();
        [SerializeField] private UnityEvent<MapTable, string> portUnlocked = new();
        [SerializeField] private UnityEvent<SteeringController, StationMode> stationEntered = new();
        [SerializeField] private UnityEvent<SeagullSpawner> chaseStarted = new();
        [SerializeField] private UnityEvent<GraphicalTutorialPopup> tutorialConfirmed = new();

        public UnityEvent<PortDiscovery> OnPortDiscovered => portDiscovered;
        public UnityEvent<MapTable, string> OnPortUnlocked => portUnlocked;
        public UnityEvent<SteeringController, StationMode> OnStationEntered => stationEntered;
        public UnityEvent<SeagullSpawner> OnChaseStarted => chaseStarted;
        public UnityEvent<GraphicalTutorialPopup> OnTutorialConfirmed => tutorialConfirmed;
    }
}
