using UnityEngine;

namespace Dylan
{
    public class IslandDiscovery : MonoBehaviour
    {
        [SerializeField] private MapTable mapTable;
        [SerializeField] private SailingEvents sailingEvents;
        [SerializeField] private IslandProgress progress;

        private void Awake() => progress.Initialize(mapTable.PortCount);

        private void OnEnable() => sailingEvents.OnPortDiscovered.AddListener(DiscoverIsland);

        private void OnDisable() => sailingEvents.OnPortDiscovered.RemoveListener(DiscoverIsland);

        private void DiscoverIsland(PortDiscovery port)
        {
            progress.DiscoverIsland();
            if (progress.DiscoveredCount == progress.TotalCount)
                SailingAchievements.CompleteInDylanScene(SailingAchievements.IslandExplorer);
        }
    }
}
