using System.Collections.Generic;
using Shared;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit;

namespace _Sharyq
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class BucketBuddy : MonoBehaviour
    {
        public UnityEvent<float> OnFishCaught;
        public UnityEvent<bool> onHeldChanged;

        [Header("Settings")]
        [SerializeField] private float timeBetweenSpawns = 15f;
        [SerializeField] private float timeVariance = 3f;
        [SerializeField] private float minTimeBetweenSpawns = 1f;

        [Header("Traits")]
        [SerializeField] private int maxLevel = 5;
        [SerializeField] private int maxStorableFish = 10;

        [Header("References")]
        [SerializeField] private GameObject fillDisplay;
        [SerializeField] private XRGrabInteractable grab;

        private int level = 1;

        /// <summary>Level can only go up, and is capped at maxLevel.</summary>
        public int BuddyLevel
        {
            get => level;
            set
            {
                if (value < level)
                    return;
                level = Mathf.Min(value, maxLevel);
            }
        }

        private int baitInInventory = 0; // not used yet
        private readonly Dictionary<string, int> resourceAmounts = new Dictionary<string, int>();

        private FishingResources _fishingResources;
        private float _currentTime = 0f;
        private float _currentTimeMax = 0f;

        private bool isHeld = false;
        private bool hasBeenPlaced = false;
        private Rigidbody body;

        private void Awake()
        {
            if (grab == null) grab = GetComponent<XRGrabInteractable>();

            body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            }

            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        private void Start()
        {
            CreateMaxTime();
        }

        private void Update()
        {
            if (!CanCatchFish())
                return;

            _currentTime += Time.deltaTime;

            if (_currentTime >= _currentTimeMax)
            {
                CatchFish();
                _currentTime = 0f;
                CreateMaxTime();
            }
        }

        private void LateUpdate()
        {
            Vector3 euler = transform.eulerAngles;
            if (Mathf.Approximately(euler.x, 0f) && Mathf.Approximately(euler.z, 0f)) return;
            transform.rotation = Quaternion.Euler(0f, euler.y, 0f);
            if (body != null && !body.isKinematic) body.angularVelocity = Vector3.zero;
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            SetHeld(true);
        }

        private void OnReleased(SelectExitEventArgs args)
        {
            SetHeld(grab.isSelected);
        }

        private void SetHeld(bool held)
        {
            if (isHeld == held) return;
            isHeld = held;

            if (!isHeld) hasBeenPlaced = true;

            if (fillDisplay != null) fillDisplay.SetActive(!isHeld);
            onHeldChanged?.Invoke(isHeld);
        }

        /// <summary>
        /// Finds the FishingResources manager in the scene and moves every
        /// stored fish into its matching Resource, then empties the bucket.
        /// </summary>
        public void DepositFish()
        {
            if (_fishingResources == null)
                _fishingResources = FindFirstObjectByType<FishingResources>();

            if (_fishingResources == null)
            {
                Debug.LogWarning($"{name}: No FishingResources found in the scene.", this);
                return;
            }

            foreach (var pair in resourceAmounts)
            {
                if (_fishingResources.TryGet(pair.Key, out Resource resource))
                    resource.Value += pair.Value;
                else
                    Debug.LogWarning($"{name}: No resource named '{pair.Key}'.", this);
            }

            resourceAmounts.Clear();
            OnFishCaught?.Invoke(0f); // bucket is empty, update any fill indicator
        }

        private string GetRandomFish()
        {
            Dictionary<string, float> probabilities = new Dictionary<string, float>
            {
                { "Salmon", 0f },
                { "Tuna", 0f },
                { "Flounder", 0f },
                { "Secret", 0f }
            };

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
                total += val;

            float roll = Random.Range(0f, total);
            float cumulative = 0f;
            foreach (var pair in probabilities)
            {
                cumulative += pair.Value;
                if (roll <= cumulative)
                    return pair.Key;
            }

            return "Salmon";
        }

        private void CatchFish()
        {
            string fish = GetRandomFish();
            resourceAmounts.TryGetValue(fish, out int current);
            resourceAmounts[fish] = current + 1;

            OnFishCaught?.Invoke(GetTotalFish() / (float)maxStorableFish);
        }

        private bool CanCatchFish()
        {
            return hasBeenPlaced && !isHeld && GetTotalFish() < maxStorableFish;
        }

        private void CreateMaxTime()
        {
            float variance = Random.Range(-timeVariance, timeVariance);
            _currentTimeMax = Mathf.Max(minTimeBetweenSpawns, timeBetweenSpawns + variance);
        }

        private int GetTotalFish()
        {
            int total = 0;
            foreach (var amount in resourceAmounts.Values)
                total += amount;
            return total;
        }

        private void OnDestroy()
        {
            if (grab == null) return;
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnReleased);
        }
    }
}