using Rishi;
using UnityEngine;

namespace Dylan
{
    public class GeneratedIslandPorts : MonoBehaviour
    {
        [SerializeField] private IslandPorts placement;
        [SerializeField] private MapTable mapTable;
        [SerializeField] private IslandProgress progress;
        [SerializeField] private PortDiscovery portTemplate;

        private void OnEnable() => placement.PlacementUpdated += AddMissingPorts;
        private void OnDisable() => placement.PlacementUpdated -= AddMissingPorts;

        private void AddMissingPorts()
        {
            foreach (var island in WorldGenerator.Instance.Islands)
            {
                if (placement.HasPort(island)) continue;

                var port = Instantiate(portTemplate, transform);
                if (!placement.TryPlacePort(port, island))
                {
                    Destroy(port.gameObject);
                    continue;
                }

                port.name = $"port{mapTable.PortCount + 1}";
                port.gameObject.SetActive(true);
                mapTable.AddPort(port);
            }

            if (progress.TotalCount != mapTable.PortCount)
                progress.SetTotalCount(mapTable.PortCount);
        }
    }
}
