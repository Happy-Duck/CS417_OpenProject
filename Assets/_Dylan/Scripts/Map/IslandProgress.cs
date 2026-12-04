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
            TotalCount = totalCount;
            DiscoveredCount = 0;
            OnProgressChanged?.Invoke();
        }

        internal void DiscoverIsland()
        {
            DiscoveredCount++;
            OnProgressChanged?.Invoke();
        }
    }
}
