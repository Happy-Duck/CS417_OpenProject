using UnityEngine;
using UnityEngine.UI;

namespace Osmond.Settings
{
    /// <summary>
    /// Swaps a UI Graphic's color (and optional Outline) when High Contrast Mode is toggled.
    /// Attach to panel backgrounds, buttons, icons, or TMP_Text objects.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class HighContrastTarget : MonoBehaviour
    {
        [SerializeField] private bool captureNormalColorOnAwake = true;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color highContrastColor = Color.black;

        [Header("Optional Outline")]
        [SerializeField] private Outline targetOutline;
        [SerializeField] private bool enableOutlineInHighContrast = true;
        [SerializeField] private Color highContrastOutlineColor = Color.yellow;

        private Graphic targetGraphic;
        private bool outlineWasEnabled;
        private Color normalOutlineColor;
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
                SettingsManager.Instance.HighContrastChanged += ApplyContrast;
                ApplyContrast(SettingsManager.Instance.HighContrastMode);
            }
        }

        private void OnDisable()
        {
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.HighContrastChanged -= ApplyContrast;
            }
        }

        private void Initialize()
        {
            if (initialized) return;

            targetGraphic = GetComponent<Graphic>();
            if (captureNormalColorOnAwake && targetGraphic != null)
            {
                normalColor = targetGraphic.color;
            }

            if (targetOutline != null)
            {
                outlineWasEnabled = targetOutline.enabled;
                normalOutlineColor = targetOutline.effectColor;
            }

            initialized = true;
        }

        private void ApplyContrast(bool highContrast)
        {
            if (targetGraphic != null)
            {
                targetGraphic.color = highContrast ? highContrastColor : normalColor;
            }

            if (targetOutline != null)
            {
                if (highContrast)
                {
                    targetOutline.enabled = enableOutlineInHighContrast;
                    targetOutline.effectColor = highContrastOutlineColor;
                }
                else
                {
                    targetOutline.enabled = outlineWasEnabled;
                    targetOutline.effectColor = normalOutlineColor;
                }
            }
        }
    }
}
