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
            Debug.Log("FISH HIT EVENT RECEIVED!");

            AchievementsManager m = AchievementsManager.Instance;

            if (m == null)
            {
                Debug.LogError("ERROR: No AchievementsManager found!");
                return;
            }

            Debug.Log("AchievementsManager found!");

            if (string.IsNullOrEmpty(counterId))
            {
                Debug.LogError("ERROR: Counter ID is empty!");
                return;
            }

            Debug.Log("Counter ID: " + counterId);

            counts.TryGetValue(counterId, out int n);
            n++;
            counts[counterId] = n;

            Debug.Log("Fish count is now: " + n);

            foreach (Tier t in tiers)
            {
                Debug.Log("Checking achievement: " + t.achievementName
                    + " | Target: " + t.target);

                if (!string.IsNullOrEmpty(t.achievementName) && n >= t.target)
                {
                    Debug.Log("Attempting to unlock: " + t.achievementName);
                    m.CompleteAchievement(t.achievementName);
                }
            }
        }

    }
}