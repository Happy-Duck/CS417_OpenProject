using Shared;
using UnityEngine;

namespace _Sharyq
{
    public class RodStats : MonoBehaviour
    {
        [SerializeField] float perfectTimeScale = 1f;
        [SerializeField] float failTimeScale = 1f;
        [SerializeField] private Stat rodTierStat;
        [SerializeField] private float[] perfectTierMultipliers = { 1f, 1.5f, 2f };
        [SerializeField] private float[] failTierMultipliers = { 1f, 1.5f, 2f };

        public float PerfectTimeScale => perfectTimeScale * GetTierMultiplier(perfectTierMultipliers);
        public float FailTimeScale => failTimeScale * GetTierMultiplier(failTierMultipliers);

        private float GetTierMultiplier(float[] multipliers)
        {
            if (rodTierStat == null || multipliers == null || multipliers.Length == 0)
                return 1f;

            int tier = Mathf.Clamp(Mathf.RoundToInt(rodTierStat.Value), 0, multipliers.Length - 1);
            return multipliers[tier];
        }
    }
}