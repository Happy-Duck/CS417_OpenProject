using UnityEngine;
using Shared;

namespace Alyssa
{
    public class ResourceAchievement : MonoBehaviour
    {
        [System.Serializable]
        public class Goal
        {
            public Resource resource;
            public float atLeast = 10f;
            public string achievementName;
        }

        public Goal[] goals;

        bool[] done;

        void Awake() { done = new bool[goals.Length]; }

        void Update()
        {
            AchievementsManager m = AchievementsManager.Instance;
            if (m == null) return;

            for (int i = 0; i < goals.Length; i++)
            {
                Goal g = goals[i];
                if (done[i] || g.resource == null || string.IsNullOrEmpty(g.achievementName)) continue;
                if (g.resource.Value < g.atLeast) continue;

                done[i] = true;
                m.CompleteAchievement(g.achievementName);
            }
        }
    }
}