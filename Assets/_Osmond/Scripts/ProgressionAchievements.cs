using System.Collections.Generic;
using _Sharyq;
using Osmond;
using Shared;
using UnityEngine;

namespace Osmond
{
    [System.Serializable]
    public struct UpgradeAchievementMapping
    {
        public SO_Upgrade targetUpgrade;
        public string achievementName;
    }
}

public class ProgressionAchievements : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private ResearchTree researchTree;

    [SerializeField]
    private Dubloons dubloons;

    [SerializeField]
    private CustomerSpawner customerSpawner;

    [SerializeField]
    private CountCatches countCatches;

    [Header("Maxed Upgrade Achievements")]
    [SerializeField]
    private List<UpgradeAchievementMapping> upgradeAchievements = new List<UpgradeAchievementMapping>();

    [Header("Daily Milestone Achievements")]
    [SerializeField]
    private int dailyMoneyTarget = 1000;

    [SerializeField]
    private string dailyMoneyAchievement;

    [SerializeField]
    private int dailyCustomersTarget = 20;

    [SerializeField]
    private string dailyCustomersAchievement;

    [SerializeField]
    private int dailyFishTarget = 50;

    [SerializeField]
    private string dailyFishAchievement;

    [SerializeField]
    private float checkInterval = 0.25f;

    private float nextCheckTime;
    private readonly HashSet<string> missingAchievementWarnings = new HashSet<string>();

    private void Awake()
    {
        if (researchTree == null)
            researchTree = FindAnyObjectByType<ResearchTree>(FindObjectsInactive.Include);

        if (dubloons == null)
            dubloons = FindAnyObjectByType<Dubloons>(FindObjectsInactive.Include);

        if (customerSpawner == null)
            customerSpawner = FindAnyObjectByType<CustomerSpawner>(FindObjectsInactive.Include);

        if (countCatches == null)
            countCatches = FindAnyObjectByType<CountCatches>(FindObjectsInactive.Include);
    }

    private void OnEnable()
    {
        if (researchTree != null)
            researchTree.OnUpgradeNodeUnlocked.AddListener(OnUpgradeNodeUnlocked);
    }

    private void OnDisable()
    {
        if (researchTree != null)
            researchTree.OnUpgradeNodeUnlocked.RemoveListener(OnUpgradeNodeUnlocked);
    }

    private void Update()
    {
        if (Time.time < nextCheckTime) return;

        nextCheckTime = Time.time + Mathf.Max(0.05f, checkInterval);
        CheckDailyAchievements();
    }

    private void OnUpgradeNodeUnlocked(SO_Upgrade unlockedUpgrade)
    {
        if (unlockedUpgrade == null || AchievementsManager.Instance == null) return;

        foreach (UpgradeAchievementMapping mapping in upgradeAchievements)
        {
            if (mapping.targetUpgrade == unlockedUpgrade && !string.IsNullOrEmpty(mapping.achievementName))
            {
                AchievementsManager.Instance.CompleteAchievement(mapping.achievementName);
            }
        }
    }

    public void CheckDailyAchievements()
    {
        AchievementsManager manager = AchievementsManager.Instance;
        if (manager == null) return;

        if (dubloons != null)
            TryCompleteDailyMilestone(manager, dailyMoneyAchievement, dubloons.todaysDubloons, dailyMoneyTarget);

        if (customerSpawner != null)
            TryCompleteDailyMilestone(manager, dailyCustomersAchievement, customerSpawner.served, dailyCustomersTarget);

        if (countCatches != null)
            TryCompleteDailyMilestone(manager, dailyFishAchievement, countCatches.GetTotalFish(), dailyFishTarget);
    }

    private void TryCompleteDailyMilestone(AchievementsManager manager, string achievementName, int currentValue, int targetValue)
    {
        if (string.IsNullOrEmpty(achievementName) || currentValue < targetValue) return;

        if (!manager.TryGetAchievementByName(achievementName, out AchievementsManager.Achievement achievement))
        {
            if (missingAchievementWarnings.Add(achievementName))
                Debug.LogWarning($"ProgressionAchievements: Achievement '{achievementName}' not found in AchievementsManager.", this);
            return;
        }

        if (achievement.Achieved) return;

        manager.CompleteAchievement(achievementName);
    }
}
