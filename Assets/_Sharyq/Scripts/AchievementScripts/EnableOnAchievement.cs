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
        private AchievementsManager am;

        private void Start()
        {
            am = AchievementsManager.Instance;
            if (am == null)
            {
                Debug.LogError("AchievementsManager.Instance is null. Is it in the scene and active?", this);
                return;
            }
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

