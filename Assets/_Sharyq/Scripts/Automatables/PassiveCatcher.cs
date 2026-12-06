using System.Collections.Generic;
using Shared;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace _Sharyq
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public abstract class PassiveCatcher : MonoBehaviour
    {
        public UnityEvent<float> OnFishCaught;
        public UnityEvent<bool> onHeldChanged;

        [Header("Settings")]
        [SerializeField] protected float timeBetweenSpawns = 15f;
        [SerializeField] protected float timeVariance = 3f;
        [SerializeField] protected float minTimeBetweenSpawns = 1f;

        [Header("Traits")]
        [SerializeField] protected int maxLevel = 5;
        [SerializeField] protected int maxStorableFish = 10;

        [Header("References")]
        [SerializeField] protected GameObject fillDisplay;
        [SerializeField] protected XRGrabInteractable grab;

        protected int level = 1;

        /// <summary>Level can only go up, and is capped at maxLevel.</summary>
        public int BuddyLevel
        {
            get => level;
            set
            {
                if (value < level) return;
                level = Mathf.Min(value, maxLevel);
            }
        }

        protected readonly Dictionary<string, int> resourceAmounts = new Dictionary<string, int>();

        private FishingResources _fishingResources;
        private float _currentTime;
        private float _currentTimeMax;

        protected bool isHeld;
        protected bool hasBeenPlaced;
        protected Rigidbody body;

        /// <summary>Each subclass decides what it catches.</summary>
        protected abstract string GetRandomFish();

        /// <summary>Override to change rotation locking, etc. Call base.Awake().</summary>
        protected virtual void Awake()
        {
            if (grab == null) grab = GetComponent<XRGrabInteractable>();

            body = GetComponent<Rigidbody>();
            if (body != null)
                body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        protected virtual void Start() => CreateMaxTime();

        protected virtual void Update()
        {
            if (!CanCatchFish()) return;

            _currentTime += Time.deltaTime;
            if (_currentTime >= _currentTimeMax)
            {
                CatchFish();
                _currentTime = 0f;
                CreateMaxTime();
            }
        }

        protected virtual void LateUpdate()
        {
            Vector3 euler = transform.eulerAngles;
            if (Mathf.Approximately(euler.x, 0f) && Mathf.Approximately(euler.z, 0f)) return;
            transform.rotation = Quaternion.Euler(0f, euler.y, 0f);
            if (body != null && !body.isKinematic) body.angularVelocity = Vector3.zero;
        }

        protected virtual void OnDestroy()
        {
            if (grab == null) return;
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnReleased);
        }

        private void OnGrabbed(SelectEnterEventArgs args) => SetHeld(true);
        private void OnReleased(SelectExitEventArgs args) => SetHeld(grab.isSelected);

        protected virtual void SetHeld(bool held)
        {
            if (isHeld == held) return;
            isHeld = held;

            if (!isHeld) hasBeenPlaced = true;

            if (fillDisplay != null) fillDisplay.SetActive(!isHeld);
            onHeldChanged?.Invoke(isHeld);
        }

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
            OnFishCaught?.Invoke(0f);
        }

        protected virtual void CatchFish()
        {
            string fish = GetRandomFish();
            resourceAmounts.TryGetValue(fish, out int current);
            resourceAmounts[fish] = current + 1;

            OnFishCaught?.Invoke(GetTotalFish() / (float)maxStorableFish);
        }

        protected virtual bool CanCatchFish()
            => hasBeenPlaced && !isHeld && GetTotalFish() < maxStorableFish;

        private void CreateMaxTime()
        {
            float variance = Random.Range(-timeVariance, timeVariance);
            _currentTimeMax = Mathf.Max(minTimeBetweenSpawns, timeBetweenSpawns + variance);
        }

        protected int GetTotalFish()
        {
            int total = 0;
            foreach (var amount in resourceAmounts.Values) total += amount;
            return total;
        }

        /// <summary>Weighted pick helper so subclasses only define their tables.</summary>
        protected static string RollWeighted(params (string name, float weight)[] table)
        {
            float total = 0f;
            foreach (var entry in table) total += entry.weight;
            if (total <= 0f) return table[0].name;

            float roll = Random.Range(0f, total);
            float cumulative = 0f;
            foreach (var entry in table)
            {
                if (entry.weight <= 0f) continue;
                cumulative += entry.weight;
                if (roll < cumulative) return entry.name;
            }
            return table[0].name;
        }
    }
}