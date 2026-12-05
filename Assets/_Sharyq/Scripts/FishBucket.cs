using UnityEngine;
using UnityEngine.Events;
using Shared;

namespace _Sharyq
{
    public class FishBucket : MonoBehaviour
    {
        public UnityEvent<float> onDeposit;

        [SerializeField] private FishingResources resources;
        [SerializeField] private int maxAmount = 10;

        private int amountInBucket = 0;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent(out FishResource fish)) return;
            if (amountInBucket >= maxAmount) return;
            if (!resources.TryGet(fish.GetResource(), out Resource resource)) return;

            // only accept what fits in the bucket
            int accepted = Mathf.Min(fish.GetAmount(), maxAmount - amountInBucket);

            resource.Add(accepted);
            amountInBucket += accepted;

            onDeposit.Invoke((float)amountInBucket / maxAmount);
            Destroy(fish.gameObject);
        }
    }
}