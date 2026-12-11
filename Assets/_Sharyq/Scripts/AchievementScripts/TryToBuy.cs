using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Shared;

namespace _Sharyq {
    public class TryToBuy : MonoBehaviour
    {
        public UnityEvent OnBought;
        [Tooltip("Only used when the scene has no Dubloons wallet.")]
        [SerializeField] private Resource resource;
        [SerializeField] private int amount;
        [SerializeField] private GameObject revealObj;
        [Tooltip("The ship's wallet. Empty = the one in the scene.")]
        [SerializeField] private Dubloons dubloons;

        public void TrySpend()
        {
            if (dubloons == null) dubloons = FindAnyObjectByType<Dubloons>();
            bool success;
            if (dubloons != null)
            {
                success = dubloons.dubloons >= amount;
                if (success) dubloons.Subtract(amount);
            }
            else success = resource != null && resource.TrySpend(amount);
            if (success)
            {
                revealObj.SetActive(true);
                gameObject.SetActive(false);
                OnBought.Invoke();
            }
        }
    }
}
