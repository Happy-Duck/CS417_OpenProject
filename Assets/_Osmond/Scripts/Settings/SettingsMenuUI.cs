using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Osmond.Settings
{
    /// <summary>
    /// Binds a settings panel's Sliders, Toggles, and optional value labels to SettingsManager.
    /// Drop this on your Settings Menu root and assign the UI references in the Inspector.
    /// </summary>
    public class SettingsMenuUI : MonoBehaviour
    {
        [Header("Sliders")]
        [SerializeField] private Slider audioSlider;
        [SerializeField] private TMP_Text audioValueText;

        [Space(6)]
        [SerializeField] private Slider heightSlider;
        [SerializeField] private TMP_Text heightValueText;

        [Space(6)]
        [SerializeField] private Slider textSizeSlider;
        [SerializeField] private TMP_Text textSizeValueText;

        [Header("Toggles")]
        [SerializeField] private Toggle highContrastToggle;
        [SerializeField] private Toggle simplifiedTextToggle;

        [Header("Optional Actions")]
        [SerializeField] private Button resetDefaultsButton;

        private SettingsManager manager;

        private void OnEnable()
        {
            manager = SettingsManager.Instance != null
                ? SettingsManager.Instance
                : FindAnyObjectByType<SettingsManager>(FindObjectsInactive.Include);

            if (manager == null)
            {
                Debug.LogWarning("[SettingsMenuUI] No SettingsManager found in scene.", this);
                return;
            }

            ConfigureSliderBounds();
            SyncFromManager();
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void ConfigureSliderBounds()
        {
            if (audioSlider != null)
            {
                audioSlider.minValue = 0f;
                audioSlider.maxValue = 1f;
            }

            if (heightSlider != null)
            {
                heightSlider.minValue = manager.MinHeightOffset;
                heightSlider.maxValue = manager.MaxHeightOffset;
            }

            if (textSizeSlider != null)
            {
                textSizeSlider.minValue = manager.MinTextScale;
                textSizeSlider.maxValue = manager.MaxTextScale;
            }
        }

        private void SyncFromManager()
        {
            if (audioSlider != null)
            {
                audioSlider.SetValueWithoutNotify(manager.MasterVolume);
            }
            UpdateAudioLabel(manager.MasterVolume);

            if (heightSlider != null)
            {
                heightSlider.SetValueWithoutNotify(manager.HeightOffset);
            }
            UpdateHeightLabel(manager.HeightOffset);

            if (textSizeSlider != null)
            {
                textSizeSlider.SetValueWithoutNotify(manager.TextScale);
            }
            UpdateTextSizeLabel(manager.TextScale);

            if (highContrastToggle != null)
            {
                highContrastToggle.SetIsOnWithoutNotify(manager.HighContrastMode);
            }

            if (simplifiedTextToggle != null)
            {
                simplifiedTextToggle.SetIsOnWithoutNotify(manager.SimplifiedTextMode);
            }
        }

        private void Subscribe()
        {
            if (audioSlider != null) audioSlider.onValueChanged.AddListener(HandleAudioChanged);
            if (heightSlider != null) heightSlider.onValueChanged.AddListener(HandleHeightChanged);
            if (textSizeSlider != null) textSizeSlider.onValueChanged.AddListener(HandleTextSizeChanged);
            if (highContrastToggle != null) highContrastToggle.onValueChanged.AddListener(HandleHighContrastChanged);
            if (simplifiedTextToggle != null) simplifiedTextToggle.onValueChanged.AddListener(HandleSimplifiedTextChanged);
            if (resetDefaultsButton != null) resetDefaultsButton.onClick.AddListener(HandleResetClicked);
        }

        private void Unsubscribe()
        {
            if (audioSlider != null) audioSlider.onValueChanged.RemoveListener(HandleAudioChanged);
            if (heightSlider != null) heightSlider.onValueChanged.RemoveListener(HandleHeightChanged);
            if (textSizeSlider != null) textSizeSlider.onValueChanged.RemoveListener(HandleTextSizeChanged);
            if (highContrastToggle != null) highContrastToggle.onValueChanged.RemoveListener(HandleHighContrastChanged);
            if (simplifiedTextToggle != null) simplifiedTextToggle.onValueChanged.RemoveListener(HandleSimplifiedTextChanged);
            if (resetDefaultsButton != null) resetDefaultsButton.onClick.RemoveListener(HandleResetClicked);
        }

        private void HandleAudioChanged(float value)
        {
            manager.SetMasterVolume(value);
            UpdateAudioLabel(value);
        }

        private void HandleHeightChanged(float value)
        {
            manager.SetHeightOffset(value);
            UpdateHeightLabel(value);
        }

        private void HandleTextSizeChanged(float value)
        {
            manager.SetTextScale(value);
            UpdateTextSizeLabel(value);
        }

        private void HandleHighContrastChanged(bool isOn)
        {
            manager.SetHighContrastMode(isOn);
        }

        private void HandleSimplifiedTextChanged(bool isOn)
        {
            manager.SetSimplifiedTextMode(isOn);
        }

        private void HandleResetClicked()
        {
            manager.ResetToDefaults();
            SyncFromManager();
        }

        private void UpdateAudioLabel(float volume)
        {
            if (audioValueText != null)
            {
                audioValueText.text = $"{Mathf.RoundToInt(volume * 100f)}%";
            }
        }

        private void UpdateHeightLabel(float offsetMeters)
        {
            if (heightValueText != null)
            {
                heightValueText.text = $"{offsetMeters:+0.00;-0.00;0.00} m";
            }
        }

        private void UpdateTextSizeLabel(float scale)
        {
            if (textSizeValueText != null)
            {
                textSizeValueText.text = $"{Mathf.RoundToInt(scale * 100f)}%";
            }
        }
    }
}
