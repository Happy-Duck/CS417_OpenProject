using System;
using UnityEngine;

namespace Shared
{
    [CreateAssetMenu(fileName = "Burning Events", menuName = "Events/Burning Events")]
    public class BurningEvents : ScriptableObject
    {
        public int Count { get; private set; }
        public bool HasFire => Count > 0;
        public event Action<bool> OnFireStateChanged;

        public void AddFire()
        {
            Count++;
            if (Count == 1) OnFireStateChanged?.Invoke(true);
        }

        public void RemoveFire()
        {
            Count--;
            if (Count == 0) OnFireStateChanged?.Invoke(false);
        }
    }
}
