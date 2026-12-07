using System.Collections.Generic;
using UnityEngine;

namespace _Sharyq {
    public class CountCatches : MonoBehaviour
    {
        [SerializeField]
        private Hook hook;

        private Dictionary<string, int> caughtFish = new Dictionary<string, int>();

        private void OnEnable()
        {
            if (hook)
            {
                hook.OnCatchRanked += ChangeFishCaught;
            }
        }

        private void OnDisable()
        {
            if (hook)
                hook.OnCatchRanked -= ChangeFishCaught;
        }

        private void ChangeFishCaught(FishResource fihh, CatchRank catchRank, float time)
        {
            string key = fihh.GetResource();
            caughtFish.TryGetValue(key, out int count);
            caughtFish[key] = count + 1;
        }

        private int GetFishAmount(string fishType) => caughtFish.TryGetValue(fishType, out int n) ? n : 0;

        private int GetTotalFish()
        {
            int total = 0;
            foreach (var fish in caughtFish)
                total += fish.Value;
            return total;
        }

        private void ResetCounts()
        {
            caughtFish = new Dictionary<string, int>(); 
        }
    }
}
