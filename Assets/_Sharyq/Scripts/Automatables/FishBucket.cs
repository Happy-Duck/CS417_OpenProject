using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Shared;

namespace _Sharyq
{
    public class FishBucket : MonoBehaviour
    {
        public UnityEvent<float> onDeposit;
        public UnityEvent<bool> onHeldChanged;

        [SerializeField] private FishingResources resources;
        [SerializeField] private int maxAmount = 10;

        [SerializeField] private GameObject fillDisplay;
        [SerializeField] private XRGrabInteractable grab;

        private int amountInBucket = 0;
        private bool isHeld = false;

        private Rigidbody body;
        private readonly List<Collider> solidColliders = new List<Collider>();
        private readonly List<LayerMask> originalExcludes = new List<LayerMask>();

        private void Awake()
        {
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
            if (amountInBucket >= maxAmount) return;
            if (!resources.TryGet(fish.GetResource(), out Resource resource)) return;

            int accepted = Mathf.Min(fish.GetAmount(), maxAmount - amountInBucket);

            resource.Add(accepted);
            amountInBucket += accepted;

            onDeposit.Invoke((float)amountInBucket / maxAmount);
            Destroy(fish.gameObject);
        }

        private void OnDestroy()
        {
            if (grab == null) return;
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnReleased);
        }
    }
}