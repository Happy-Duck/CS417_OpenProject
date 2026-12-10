using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Shared;

namespace _Sharyq {
    public class TryToBuy : MonoBehaviour
    {
        public UnityEvent OnBought;
        [SerializeField] private Resource resource;
        [SerializeField] private int amount;
        [SerializeField] private GameObject revealObj;

        public void TrySpend()
        {
            var success = resource.TrySpend(amount);
            if (success)
            {
                revealObj.SetActive(true);
                gameObject.SetActive(false);
                OnBought.Invoke();
            }
        }
    }
}
