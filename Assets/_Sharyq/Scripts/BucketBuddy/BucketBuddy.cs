using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace _Sharyq
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class BucketBuddy : MonoBehaviour
    {
        public UnityEvent<float> OnFishCaught;
        [Header("Settings")]
        [SerializeField]
        private float timeBetweenSpawns = 15f;
        [SerializeField]
        private float timeVariance = 3f;
        
        [Header("Traits")]
        // traits
        [SerializeField] private int maxLevel = 5;
        [SerializeField] private int maxStorableFish = 10;
        private int level = 1;
        public int BuddyLevel
        {
            get => level;
            set
            {
                if (value < level)
                    return;
                if (value >= maxLevel)
                    value = maxLevel;
                else
                    level = value;
            }
        }

        private int baitInInventory = 0;
        private Dictionary<string, int> resourceAmounts = new Dictionary<string, int>();
        
        private float _currentTime = 0f;
        private float _currentTimeMax = 0f;

        private void Start()
        {
            CreateMaxTime();
        }
        
        private void Update()
        {
            if (CanCatchFish())
                _currentTime += Time.deltaTime;

            if (_currentTime >= _currentTimeMax)
                CatchFish();
        }

        private string GetRandomFish()
        {
            Dictionary<string, float> probabilities = new Dictionary<string, float>();
            probabilities.Add("Salmon", 0f);
            probabilities.Add("Tuna", 0f);
            probabilities.Add("Flounder", 0f);
            probabilities.Add("Secret", 0f);
            switch (level)
            {
                case 2:
                    probabilities["Salmon"] = 0.50f;
                    probabilities["Tuna"] = 0.30f;
                    probabilities["Flounder"] = 0.20f;
                    break;
                case 3:
                    probabilities["Salmon"] = 0.33f;
                    probabilities["Tuna"] = 0.33f;
                    probabilities["Flounder"] = 0.33f;
                    break;
                case 4:
                    probabilities["Tuna"] = 0.50f;
                    probabilities["Flounder"] = 0.45f;
                    probabilities["Secret"] = 0.05f;
                    break;
                case 5:
                    probabilities["Flounder"] = 0.20f;
                    probabilities["Secret"] = 0.80f;
                    break;
                default:
                    probabilities["Salmon"] = 0.75f;
                    probabilities["Tuna"] = 0.25f;
                    break;
            }

            float total = 0f;
            foreach (var val in probabilities.Values)
            {
                total += val;
            }
            
            float roll = Random.Range(0f, total);
            float cumulative = 0f;
            foreach (var pair in probabilities)
            {
                cumulative += pair.Value;
                if (roll <= cumulative)
                {
                    return pair.Key;
                }
            }

            return "Salmon";
        }

        private void CatchFish()
        {
            resourceAmounts.Add(GetRandomFish(), 1);
            OnFishCaught.Invoke(GetTotalFish()/10);
        }

        private bool CanCatchFish()
        {
            throw new System.NotImplementedException();
        }

        private void CreateMaxTime()
        {
            float rangeToAdd = Random.Range(0f, timeBetweenSpawns);
            _currentTimeMax += rangeToAdd;
        }

        private int GetTotalFish()
        {
            int total = 0;
            foreach (var resourceAmount in resourceAmounts.Values)
            {
                total += resourceAmount;
            }
            return total;
        }
    }
}