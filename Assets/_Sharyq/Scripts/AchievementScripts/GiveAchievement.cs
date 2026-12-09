using UnityEngine;
using Shared;

namespace _Sharyq
{
    public class GiveAchievement : MonoBehaviour
    {
        [SerializeField] private string achievement;
        private AchievementsManager am;

        private void Awake()
        {
            am = AchievementsManager.Instance;
        }
        public void Completed()
        {
            am.CompleteAchievement(achievement);
            enabled = false;
        }
    }
}

