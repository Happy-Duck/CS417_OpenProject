using UnityEngine;
using UnityEngine.Events;
using Shared;

namespace _Sharyq
{
    public class FishBucket : MonoBehaviour
    {
        public UnityEvent<float> onDeposit;
        
        [SerializeField]
        private int maxAmount = 10;
        
        private int amountInBucket = 0;
        
        void OnTriggerEnter(Collider other)
        {
            FishResource fish = other.GetComponent<FishResource>();
            if (fish == null) return;
            if (amountInBucket > maxAmount) return;
            
            ResourceManager.Instance.Add(fish.GetResource(), fish.GetAmount());
            amountInBucket += fish.GetAmount();
            if (amountInBucket > maxAmount)
                amountInBucket = maxAmount;
            onDeposit.Invoke(amountInBucket/10);
            Destroy(fish.gameObject);
        }
    }
}
