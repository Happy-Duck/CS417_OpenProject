using TMPro;
using UnityEngine;

namespace Osmond.Settings
{
    /// <summary>
    /// Ensures a TMP_Text uses the SettingsManager readable font when Simplified Text Mode is enabled.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class SimplifiableText : MonoBehaviour
    {
        private TMP_Text targetText;

        private void Awake()
        {
            targetText = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            if (targetText == null)
            {
                targetText = GetComponent<TMP_Text>();
            }

            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.SimplifiedTextChanged += HandleSimplifiedChanged;
                SettingsManager.Instance.ApplyFontTo(targetText);
            }
        }

        private void OnDisable()
        {
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.SimplifiedTextChanged -= HandleSimplifiedChanged;
            }
        }

        private void HandleSimplifiedChanged(bool _)
        {
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.ApplyFontTo(targetText);
            }
        }
    }
}
