using TMPro;
using UnityEngine;

namespace Dylan
{
    public class IslandProgressDisplay : MonoBehaviour
    {
        [SerializeField] private IslandProgress progress;
        [SerializeField] private TMP_Text label;

        private void OnEnable()
        {
            progress.OnProgressChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => progress.OnProgressChanged -= Refresh;

        private void Refresh() => label.text = $"Islands discovered: {progress.DiscoveredCount}/{progress.TotalCount}";
    }
}
