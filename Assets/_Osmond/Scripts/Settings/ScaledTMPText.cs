using TMPro;
using UnityEngine;

namespace Osmond.Settings
{
    /// <summary>
    /// Scales a TMP_Text element's font size by SettingsManager.TextScale.
    /// Captures the authored font size on Awake so repeated changes never drift.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class ScaledTMPText : MonoBehaviour
    {
        [Tooltip("Optional multiplier on top of the global TextScale.")]
        [SerializeField] private float localScaleMultiplier = 1f;

        private TMP_Text targetText;
        private float baseFontSize;
        private float baseFontSizeMin;
        private float baseFontSizeMax;
        private bool initialized;

        private void Awake()
        {
            CacheBaseSizes();
        }

        private void OnEnable()
        {
            CacheBaseSizes();

            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.TextScaleChanged += ApplyScale;
                ApplyScale(SettingsManager.Instance.TextScale);
            }
        }

        private void OnDisable()
        {
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.TextScaleChanged -= ApplyScale;
            }
        }

        private void CacheBaseSizes()
        {
            if (initialized) return;

            targetText = GetComponent<TMP_Text>();
            baseFontSize = targetText.fontSize;
            baseFontSizeMin = targetText.fontSizeMin;
            baseFontSizeMax = targetText.fontSizeMax;
            initialized = true;
        }

        private void ApplyScale(float textScale)
        {
            if (targetText == null) return;

            float factor = textScale * localScaleMultiplier;
            if (targetText.enableAutoSizing)
            {
                targetText.fontSizeMin = baseFontSizeMin * factor;
                targetText.fontSizeMax = baseFontSizeMax * factor;
            }
            else
            {
                targetText.fontSize = baseFontSize * factor;
            }
        }
    }
}
