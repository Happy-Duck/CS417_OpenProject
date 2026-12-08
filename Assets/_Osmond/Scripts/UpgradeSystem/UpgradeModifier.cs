using UnityEngine;
using Shared;
using System.Collections.Generic;

namespace Osmond
{
    [System.Serializable]
    public struct UpgradeModifier
    {
        public Shared.Stat targetStat;
        public StatModifierType statModifierType;
        public float amount;
    }
}