using Osmond;
using Shared;
using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using UnityEditor.ShaderKeywordFilter;

public class ResearchTree : MonoBehaviour
{
    [SerializeField]
    private List<SO_Upgrade> upgradeList;

    [SerializeField]
    private Dubloons dubloons;

    public UnityEvent OnUpgradeUnlocked;

    void Start()
    {
        ResetUpgrades();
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
        return !IsUnlocked(upgrade) && ArePrerequisitesMet(upgrade) && dubloons.dubloons >= upgrade.DubloonCost;
    }

    public void TryUnlockNode(SO_Upgrade upgrade)
    {
        if (!CanUnlockNode(upgrade)) return;

        dubloons.dubloons -= upgrade.DubloonCost;
        upgrade.IsUnlocked = true;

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

        OnUpgradeUnlocked?.Invoke();
    }
}
