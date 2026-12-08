using TMPro;
using UnityEngine;

namespace Osmond.Settings
{
    /// <summary>
    /// Swaps a TMP_Text's content between standard and simplified wording
    /// when Simplified Text Mode is toggled.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class SimplifiableText : MonoBehaviour
    {
        [Tooltip("Leave empty to automatically capture the TMP_Text's initial text on Awake.")]
        [TextArea(2, 6)]
        [SerializeField] private string standardText;

        [TextArea(2, 6)]
        [SerializeField] private string simplifiedText;

        private TMP_Text targetText;
        private bool initialized;

        private void Awake()
        {
            Initialize();
        }

        private void OnEnable()
        {
            Initialize();

            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.SimplifiedTextChanged += ApplyText;
                ApplyText(SettingsManager.Instance.SimplifiedTextMode);
            }
        }

        private void OnDisable()
        {
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.SimplifiedTextChanged -= ApplyText;
            }
        }

        /// <summary>
        /// Updates both text variants at runtime if text is populated dynamically by another script.
        /// </summary>
        public void SetTexts(string standard, string simplified)
        {
            Initialize();
            standardText = standard;
            simplifiedText = simplified;

            bool useSimplified = SettingsManager.Instance != null && SettingsManager.Instance.SimplifiedTextMode;
            ApplyText(useSimplified);
        }

        private void Initialize()
        {
            if (initialized) return;

            targetText = GetComponent<TMP_Text>();
            if (string.IsNullOrEmpty(standardText) && targetText != null)
            {
                standardText = targetText.text;
            }

            initialized = true;
        }

        private void ApplyText(bool useSimplified)
        {
            if (targetText == null) return;

            if (useSimplified && !string.IsNullOrEmpty(simplifiedText))
            {
                targetText.text = simplifiedText;
            }
            else if (!string.IsNullOrEmpty(standardText))
            {
                targetText.text = standardText;
            }
        }
    }
}
