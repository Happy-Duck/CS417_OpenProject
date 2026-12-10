using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;
using Osmond;

[CreateAssetMenu(fileName = "SO_Upgrade", menuName = "Scriptable Objects/Upgrade Node")]
public class SO_Upgrade : ScriptableObject
{
    [Header("UI and General Info")]
    public int UpgradeId;
    public string DisplayName;
    public string Description;
    public Sprite Icon;

    [Header("Technical Details")]
    public int DubloonCost;

    public List<UpgradeModifier> UpgradeEffects;

    public List<SO_Upgrade> Prerequisites; 

    [NonSerialized]
    public bool IsUnlocked = false;

    private void OnEnable()
    {
        hideFlags |= HideFlags.DontUnloadUnusedAsset;
        IsUnlocked = false;
    }
}
