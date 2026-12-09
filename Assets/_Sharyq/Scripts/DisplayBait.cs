using UnityEngine;
using Shared;
using TMPro;

namespace _Sharyq
{
    public class DisplayBait : MonoBehaviour
    {
        [SerializeField] private Resource bait;
        [SerializeField] private TMP_Text textField;

        private void OnEnable()
        {
            if (bait == null || textField == null)
            {
                Debug.LogWarning($"{nameof(DisplayBait)} on {name} is missing a reference.", this);
                return;
            }

            bait.OnResourceChanged += UpdateText;
            UpdateText(bait.Value); // show the current value immediately
        }

        private void OnDisable()
        {
            if (bait != null)
                bait.OnResourceChanged -= UpdateText;
        }

        private void UpdateText(float value)
        {
            textField.text = $"{value:0} Bait";
        }
    }
}