using System.Collections.Generic;
using UnityEngine;
using Shared;

namespace Alyssa
{
    public class AchievementCounter : MonoBehaviour
    {
        [System.Serializable]
        public class Tier
        {
            public string achievementName;
            public int target = 1;
        }

        [Tooltip("Components with the same Counter Id share one tally, even on different prefabs")]
        public string counterId;
        public Tier[] tiers;

        static readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { counts.Clear(); }

        // Hook any UnityEvent to this

        public void Hit()
        {
            AchievementsManager m = AchievementsManager.Instance;

            if (m == null)
            {
                Debug.LogError("ERROR: No AchievementsManager found!");
                return;
            }

            if (string.IsNullOrEmpty(counterId))
            {
                Debug.LogError("ERROR: Counter ID is empty!");
                return;
            }

            counts.TryGetValue(counterId, out int n);
            n++;
            counts[counterId] = n;

            foreach (Tier t in tiers)
            {
                if (!string.IsNullOrEmpty(t.achievementName) && n >= t.target)
                {
                    m.CompleteAchievement(t.achievementName);
                }
            }
        }

    }
}