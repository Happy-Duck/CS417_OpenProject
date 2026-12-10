using System;
using UnityEngine;

namespace Dylan
{
    [CreateAssetMenu(fileName = "Island Progress", menuName = "Events/Island Progress")]
    public class IslandProgress : ScriptableObject
    {
        public int DiscoveredCount { get; private set; }
        public int TotalCount { get; private set; }
        public event Action OnProgressChanged;

        internal void Initialize(int totalCount)
        {
            DiscoveredCount = 0;
            SetTotalCount(totalCount);
        }

        internal void SetTotalCount(int totalCount)
        {
            TotalCount = totalCount;
            OnProgressChanged?.Invoke();
        }

        internal void DiscoverIsland()
        {
            DiscoveredCount++;
            OnProgressChanged?.Invoke();
        }
    }
}
