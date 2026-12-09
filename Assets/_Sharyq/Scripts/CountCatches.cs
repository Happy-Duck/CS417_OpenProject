using System.Collections.Generic;
using UnityEngine;
using Osmond;

namespace _Sharyq {
    public class CountCatches : MonoBehaviour
    {
        [SerializeField]
        private Hook hook;

        private Dictionary<FishType, Osmond.FishStats> caughtFish = new Dictionary<FishType, Osmond.FishStats>();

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
            {
                hook.OnCatchRanked -= ChangeFishCaught;
            }
        }

        private void ChangeFishCaught(FishResource fihh, CatchRank catchRank, float time)
        {
            if (!caughtFish.TryGetValue(fihh.FishType, out Osmond.FishStats stats))
            {
                stats = new Osmond.FishStats();
                caughtFish[fihh.FishType] = stats;
            }
            stats.AddCount(catchRank);
        }

        private int GetFishAmount(FishType fishType)
        {
            if (!caughtFish.TryGetValue(fishType, out Osmond.FishStats stats)) return 0;
            return stats.perfectCount + stats.goodCount;
        }

        public int GetTotalFish()
        {
            int total = 0;
            foreach (var pair in caughtFish)
                total += (pair.Value.perfectCount + pair.Value.goodCount);
            return total;
        }

        public Dictionary<CatchRank, int> GetCatchRanks(FishType fihhType)
        {
            Osmond.FishStats stats = caughtFish.GetValueOrDefault<FishType, Osmond.FishStats>(fihhType, new Osmond.FishStats());
            
            return new Dictionary<CatchRank, int>
            {
                { CatchRank.Perfect, stats.perfectCount },
                { CatchRank.Good,    stats.goodCount  },
                { CatchRank.Failure, stats.failCount  } 
            };
        }

        public Dictionary<CatchRank, int> GetTotalCatchRanks()
        {
            int perfectCount = 0, goodCount = 0, failCount = 0;
            foreach (var pair in caughtFish)
            {
                perfectCount += pair.Value.perfectCount;
                goodCount += pair.Value.goodCount;
                failCount += pair.Value.failCount;
            }

            return new Dictionary<CatchRank, int>
            {
                { CatchRank.Perfect, perfectCount },
                { CatchRank.Good,    goodCount    },
                { CatchRank.Failure, failCount    }
            };
        }

        public void ResetCounts()
        {
            caughtFish = new Dictionary<FishType, Osmond.FishStats>(); 
        }

        [ContextMenu("Add 50 Fish")]
        private void AddFish()
        {
            if (!caughtFish.TryGetValue(FishType.Salmon, out Osmond.FishStats stats))
            {
                stats = new Osmond.FishStats();
                stats.perfectCount = 50;
                caughtFish[FishType.Salmon] = stats;
            }
        }
    }
}
