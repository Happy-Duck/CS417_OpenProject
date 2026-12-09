using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Shared;

namespace _Sharyq
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public abstract class PassiveCatcher : MonoBehaviour, IHarvestable
    {
        public UnityEvent<float> OnFishCaught;
        public UnityEvent<bool> onHeldChanged;
        public UnityEvent<float> onFillChanged;

        [Header("Settings")]
        [SerializeField] protected float timeBetweenSpawns = 15f;
        [SerializeField] protected float timeVariance = 3f;
        [SerializeField] protected float minTimeBetweenSpawns = 1f;
        [SerializeField] private AudioClip soundEffect;

        [Header("Traits")]
        [SerializeField] protected int maxLevel = 5;
        [SerializeField] protected Stat storageCapacityStat;
        [SerializeField] protected int maxStorableFish = 10;
        [SerializeField] private float harvestRate = 2f;

        protected int MaxStorableFish => storageCapacityStat != null
            ? Mathf.Max(1, Mathf.RoundToInt(storageCapacityStat.Value))
            : maxStorableFish;

        [Header("References")]
        [SerializeField] protected GameObject fillDisplay;
        [SerializeField] protected XRGrabInteractable grab;

        protected int level = 1;

        public int BuddyLevel
        {
            get => level;
            set
            {
                if (value < level) return;
                level = Mathf.Min(value, maxLevel);
            }
        }

        protected int storedFish;

        private FishingResources _fishingResources;
        private float _currentTime;
        private float _currentTimeMax;

        protected bool isHeld;
        protected bool hasBeenPlaced;
        protected Rigidbody body;
        private Coroutine harvestRoutine;

        protected abstract string GetRandomFish();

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

        protected virtual void OnEnable()
        {
            if (storageCapacityStat != null)
                storageCapacityStat.OnStatChanged += HandleStorageCapacityChanged;
        }

        protected virtual void OnDisable()
        {
            if (storageCapacityStat != null)
                storageCapacityStat.OnStatChanged -= HandleStorageCapacityChanged;

            harvestRoutine = null;
        }

        private void HandleStorageCapacityChanged(float _)
        {
            onFillChanged?.Invoke(storedFish / (float)MaxStorableFish);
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
            storedFish = 0;
            OnFishCaught?.Invoke(0f);
        }

        protected virtual void CatchFish()
        {
            if (!TryGetFishingResources(out FishingResources fishingResources)) return;

            string fish = GetRandomFish();
            if (!fishingResources.TryGet(fish, out Resource resource))
            {
                Debug.LogWarning($"{name}: No resource named '{fish}'.", this);
                return;
            }

            resource.Value += 1;
            storedFish++;
            if (soundEffect)
                AudioSource.PlayClipAtPoint(soundEffect, transform.position);

            OnFishCaught?.Invoke(storedFish / (float)MaxStorableFish);
        }

        protected virtual bool CanCatchFish()
            => hasBeenPlaced && !isHeld && GetTotalFish() < MaxStorableFish;

        private void CreateMaxTime()
        {
            float variance = Random.Range(-timeVariance, timeVariance);
            _currentTimeMax = Mathf.Max(minTimeBetweenSpawns, timeBetweenSpawns + variance);
        }

        protected int GetTotalFish() => storedFish;

        protected static string RollWeighted(params (string name, float weight)[] table)
        {
            float total = 0f;
            string lastPositive = null;

            foreach (var entry in table)
            {
                if (entry.weight <= 0f) continue;
                total += entry.weight;
                lastPositive = entry.name;
            }

            if (lastPositive == null) return table[0].name;

            float roll = Random.Range(0f, total);
            float cumulative = 0f;
            foreach (var entry in table)
            {
                if (entry.weight <= 0f) continue;
                cumulative += entry.weight;
                if (roll < cumulative) return entry.name;
            }

            return lastPositive;
        }

        private bool TryGetFishingResources(out FishingResources result)
        {
            if (_fishingResources == null)
                _fishingResources = FindFirstObjectByType<FishingResources>();

            result = _fishingResources;
            if (result == null)
                Debug.LogWarning($"{name}: No FishingResources found in the scene.", this);
            return result != null;
        }

        public void Harvest()
        {
            if (harvestRoutine != null || storedFish <= 0) return;
            harvestRoutine = StartCoroutine(HarvestRoutine());
        }

        private IEnumerator HarvestRoutine()
        {
            var wait = new WaitForSeconds(1f / harvestRate);

            while (!isHeld && storedFish > 0)
            {
                storedFish--;
                onFillChanged?.Invoke(storedFish / (float)MaxStorableFish);
                yield return wait;
            }

            harvestRoutine = null;
        }        
    }
}