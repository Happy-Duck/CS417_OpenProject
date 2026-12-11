using Osmond;
using Shared;
using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using System;
using TMPro;

public class ResearchTree : MonoBehaviour
{
    [SerializeField]
    private List<SO_Upgrade> upgradeList;

    [SerializeField]
    private Dubloons dubloons;

    public UnityEvent OnUpgradeUnlocked;
    public UnityEvent<SO_Upgrade> OnUpgradeNodeUnlocked;

    [SerializeField]
    private TMP_Text dubloonText;

    [SerializeField]
    private TMP_Text researchProgressText;

    [Tooltip("Shared stat, +1 for every upgrade bought.")]
    [SerializeField]
    private Stat upgradesPurchased;

    void Awake()
    {
        if (dubloons == null)
            dubloons = FindAnyObjectByType<Dubloons>(FindObjectsInactive.Include);
    }

    void Start()
    {
        ResetUpgrades();
    }

    void OnEnable()
    {
        UpdateMenuUI();
    }

    public bool IsUnlocked(SO_Upgrade upgrade)
    {
        return upgrade.IsUnlocked;
    }

    public bool ArePrerequisitesMet(SO_Upgrade upgrade)
    {
        foreach (SO_Upgrade prereq in upgrade.Prerequisites)
        {
            if (!IsUnlocked(prereq)) return false;
        }
        return true;
    }

    public bool CanUnlockNode(SO_Upgrade upgrade)
    {
        return dubloons != null && !IsUnlocked(upgrade) && ArePrerequisitesMet(upgrade) && dubloons.dubloons >= upgrade.DubloonCost;
    }

    public bool TryUnlockNode(SO_Upgrade upgrade)
    {
        if (!CanUnlockNode(upgrade)) return false;

        dubloons.dubloons -= upgrade.DubloonCost;
        upgrade.IsUnlocked = true;
        if (upgradesPurchased != null) upgradesPurchased.Add(1);

        // Activate effect payload
        foreach (UpgradeModifier upgradeMod in upgrade.UpgradeEffects)
        {
            switch (upgradeMod.statModifierType)
            {
                case StatModifierType.SET:
                    upgradeMod.targetStat.SetValue(upgradeMod.amount);
                    break;
                case StatModifierType.ADD:
                    upgradeMod.targetStat.Add(upgradeMod.amount);
                    break;
            }
        }

        OnUpgradeUnlocked.Invoke();
        OnUpgradeNodeUnlocked?.Invoke(upgrade);

        UpdateMenuUI();

        return true;
    }

    public void ResetUpgrades()
    {
        foreach (SO_Upgrade upgrade in upgradeList)
        {
            if (IsUnlocked(upgrade))
            {
                upgrade.IsUnlocked = false;
                foreach (UpgradeModifier upgradeMod in upgrade.UpgradeEffects)
                {
                    upgradeMod.targetStat.ResetValue();
                }
            }
        }

        OnUpgradeUnlocked.Invoke();
        UpdateMenuUI();
    }
    
    private float CountUnlockedUpgrades()
    {
        if (upgradeList == null || upgradeList.Count == 0) return 0f;

        int count = 0;
        foreach (SO_Upgrade upgrade in upgradeList)
        {
            if (IsUnlocked(upgrade))
            {
                count++;
            }
        }

        return count;
    }

    private void UpdateMenuUI()
    {
        if (dubloonText != null && dubloons != null)
            dubloonText.text = "Dubloons: " + dubloons.dubloons;

        if (researchProgressText != null)   
            researchProgressText.text = CountUnlockedUpgrades().ToString() + "/" + upgradeList.Count.ToString() + " Unlocked";
    }
}
