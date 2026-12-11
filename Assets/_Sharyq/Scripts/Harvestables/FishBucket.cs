using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Shared;

namespace _Sharyq
{
    public class FishBucket : MonoBehaviour, IHarvestable

    {
        public UnityEvent<float> onDeposit;
        public UnityEvent<bool> onHeldChanged;
        public UnityEvent<float> onFillChanged;

        [SerializeField] private FishingResources resources;
        [SerializeField] private Stat storageCapacityStat;
        [SerializeField] private int maxAmount = 10;
        [SerializeField] private float harvestRate = 2f;

        [Header("Audio")]
        [SerializeField] private AudioClip soundEffect;
        [SerializeField, Range(0f, 1f)] private float depositVolume = 0.4f;
        [SerializeField] private AudioClip fullSoundEffect;
        [SerializeField, Range(0f, 1f)] private float fullVolume = 0.5f;

        [SerializeField] private GameObject fillDisplay;
        [SerializeField] private XRGrabInteractable grab;

        [Header("Floating")]
        [SerializeField] private float waterLevel = -6f;
        [SerializeField] private float floatSpeed = 1.5f;
        [SerializeField] private float horizontalDamping = 6f;


        private int amountInBucket = 0;
        private bool isHeld = false;

        private int MaxAmount => storageCapacityStat != null
            ? Mathf.Max(1, Mathf.RoundToInt(storageCapacityStat.Value))
            : maxAmount;

        private Rigidbody body;
        private Coroutine harvestRoutine;
        private readonly List<Collider> solidColliders = new List<Collider>();
        private readonly List<LayerMask> originalExcludes = new List<LayerMask>();
        private AchievementsManager am;
        private bool filledBucketFirstTime = true;

        private void Awake()
        {
            am = AchievementsManager.Instance;

            if (grab == null) grab = GetComponent<XRGrabInteractable>();
            if (grab == null)
            {
                Debug.LogError("FishBucket: needs an XRGrabInteractable", this);
                return;
            }

            foreach (Collider col in GetComponentsInChildren<Collider>())
            {
                if (col.isTrigger) continue;
                solidColliders.Add(col);
                originalExcludes.Add(col.excludeLayers);
            }

            body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            }

            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        void Start()
        {
            if (resources == null)
                resources = FindFirstObjectByType<FishingResources>();
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            SetHeld(true);
        }

        private void OnReleased(SelectExitEventArgs args)
        {
            SetHeld(grab.isSelected);
        }

        private void FixedUpdate()
        {
            if (isHeld || body == null || body.isKinematic) return;

            bool inWater = body.position.y <= waterLevel + 0.01f;
            body.useGravity = !inWater;
            if (!inWater) return;

            // Bob up to the surface, drift to a stop
            Vector3 v = body.linearVelocity;
            v.y = Mathf.Clamp((waterLevel - body.position.y) * floatSpeed, -floatSpeed, floatSpeed);
            Vector3 horizontal = Vector3.MoveTowards(new Vector3(v.x, 0f, v.z), Vector3.zero, horizontalDamping * Time.fixedDeltaTime);
            body.linearVelocity = new Vector3(horizontal.x, v.y, horizontal.z);
            body.angularVelocity = Vector3.zero;
        }

        private void SetHeld(bool held)
        {
            if (isHeld == held) return;
            isHeld = held;

            if (fillDisplay != null) fillDisplay.SetActive(!isHeld);
            SetWorldCollision(!isHeld);
            onHeldChanged.Invoke(isHeld);
        }

        private void SetWorldCollision(bool enabled)
        {
            for (int i = 0; i < solidColliders.Count; i++)
            {
                if (solidColliders[i] == null) continue;
                solidColliders[i].excludeLayers = enabled ? originalExcludes[i] : ~0;
            }
        }

        private void OnEnable()
        {
            if (storageCapacityStat != null)
                storageCapacityStat.OnStatChanged += HandleStorageCapacityChanged;
        }

        private void OnDisable()
        {
            if (storageCapacityStat != null)
                storageCapacityStat.OnStatChanged -= HandleStorageCapacityChanged;
        }

        private void HandleStorageCapacityChanged(float _)
        {
            onFillChanged.Invoke((float)amountInBucket / MaxAmount);
        }

        private void LateUpdate()
        {
            Vector3 euler = transform.eulerAngles;
            if (Mathf.Approximately(euler.x, 0f) && Mathf.Approximately(euler.z, 0f)) return;
            transform.rotation = Quaternion.Euler(0f, euler.y, 0f);
            if (body != null && !body.isKinematic) body.angularVelocity = Vector3.zero;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isHeld) return;
            if (!other.TryGetComponent(out FishResource fish)) return;
            int capacity = MaxAmount;
            if (amountInBucket >= capacity) return;
            if (!resources.TryGet(fish.GetResource(), out Resource resource)) return;

            int accepted = Mathf.Min(fish.GetAmount(), capacity - amountInBucket);

            resource.Add(accepted);
            amountInBucket += accepted;
            if (amountInBucket == maxAmount && filledBucketFirstTime)
            {
                filledBucketFirstTime = false;
                am.CompleteAchievement("Put down the rod bro");
            }

            PlayDepositSound();

            onDeposit.Invoke((float)amountInBucket / capacity);
            Destroy(fish.gameObject);
        }

        private void PlayDepositSound()
        {
            bool nowFull = amountInBucket >= maxAmount && fullSoundEffect != null;
            AudioClip clip = nowFull ? fullSoundEffect : soundEffect;
            float volume = nowFull ? fullVolume : depositVolume;

            if (clip != null)
                AudioSource.PlayClipAtPoint(clip, transform.position, volume);
        }

        public void Harvest()
        {
            if (harvestRoutine != null || amountInBucket <= 0) return;
            harvestRoutine = StartCoroutine(HarvestRoutine());
        }

        private IEnumerator HarvestRoutine()
        {
            var wait = new WaitForSeconds(1f / harvestRate);

            while (amountInBucket > 0 && !isHeld)
            {
                amountInBucket--;
                onFillChanged.Invoke((float)amountInBucket / MaxAmount);
                yield return wait;
            }

            harvestRoutine = null;
        }

        private void OnDestroy()
        {
            if (grab == null) return;
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnReleased);
        }
    }
}