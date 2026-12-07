using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;
using Shared;

namespace _Sharyq {
    public class EnableOnAchievement : MonoBehaviour
    {
        [SerializeField] private string achievementName;
        [SerializeField] private List<GameObject> objects;
        private AchievementsManager am = AchievementsManager.Instance;

        private void Start()
        {
            am.onAchieved.AddListener(CheckIfComplete);
        }

        private void CheckIfComplete(string name, string desc)
        {
            if (name == achievementName)
            {
                am.onAchieved.RemoveListener(CheckIfComplete);
                foreach (var item in objects)
                {
                    item.SetActive(true);
                }
            }
        }
    }
}

