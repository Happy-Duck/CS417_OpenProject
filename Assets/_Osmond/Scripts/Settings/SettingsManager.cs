using System;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.XR;

namespace Osmond.Settings
{
    /// <summary>
    /// Main manager for VR accessibility and comfort settings, which include:
    /// master audio volume, player height offset, text scale, high contrast mode, and simplified text mode.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class SettingsManager : MonoBehaviour
    {
        private const string PrefMasterVolume = "Settings.MasterVolume";
        private const string PrefHeightOffset = "Settings.HeightOffset";
        private const string PrefTextScale = "Settings.TextScale";
        private const string PrefHighContrast = "Settings.HighContrast";
        private const string PrefSimplifiedText = "Settings.SimplifiedText";

        public static SettingsManager Instance { get; private set; }

        [Header("Persistence & Lifecycle")]
        [SerializeField] private bool persistAcrossScenes = true;
        [SerializeField] private bool saveToPlayerPrefs = true;

        [Header("Audio")]
        [Tooltip("Optional AudioMixer. If unassigned, AudioListener.volume is adjusted instead.")]
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private string mixerVolumeParameter = "MasterVolume";
        [SerializeField, Range(0f, 1f)] private float defaultMasterVolume = 1f;

        [Header("Height")]
        [Tooltip("Optional XROrigin reference. Auto-detected if left empty.")]
        [SerializeField] private XROrigin xrOrigin;
        [SerializeField] private float defaultHeightOffset = 0f;
        [SerializeField] private float minHeightOffset = -0.5f;
        [SerializeField] private float maxHeightOffset = 0.5f;

        [Header("Text Size")]
        [SerializeField] private float defaultTextScale = 1f;
        [SerializeField] private float minTextScale = 0.85f;
        [SerializeField] private float maxTextScale = 1.4f;

        [Header("Accessibility Toggles")]
        [SerializeField] private bool defaultHighContrastMode = false;
        [SerializeField] private bool defaultSimplifiedTextMode = false;

        [Header("Unity Events (Optional Inspector Wiring)")]
        public UnityEvent<float> onMasterVolumeChanged;
        public UnityEvent<float> onHeightOffsetChanged;
        public UnityEvent<float> onTextScaleChanged;
        public UnityEvent<bool> onHighContrastChanged;
        public UnityEvent<bool> onSimplifiedTextChanged;

        public event Action<float> MasterVolumeChanged;
        public event Action<float> HeightOffsetChanged;
        public event Action<float> TextScaleChanged;
        public event Action<bool> HighContrastChanged;
        public event Action<bool> SimplifiedTextChanged;

        public float MasterVolume { get; private set; }
        public float HeightOffset { get; private set; }
        public float TextScale { get; private set; }
        public bool HighContrastMode { get; private set; }
        public bool SimplifiedTextMode { get; private set; }

        public float MinHeightOffset => minHeightOffset;
        public float MaxHeightOffset => maxHeightOffset;
        public float MinTextScale => minTextScale;
        public float MaxTextScale => maxTextScale;

        private float baseCameraYOffset;
        private bool hasCapturedBaseHeight;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (persistAcrossScenes)
            {
                DontDestroyOnLoad(gameObject);
            }

            ResolveXROrigin();
            LoadSettings();
            ApplyAll();
        }

        private void Start()
        {
            // Re-apply height once after XROrigin.Start() completes camera initialization.
            ResolveXROrigin();
            ApplyHeightOffset();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetMasterVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (Mathf.Approximately(MasterVolume, clamped)) return;

            MasterVolume = clamped;
            ApplyMasterVolume();
            SaveFloat(PrefMasterVolume, MasterVolume);

            MasterVolumeChanged?.Invoke(MasterVolume);
            onMasterVolumeChanged?.Invoke(MasterVolume);
        }

        public void SetHeightOffset(float offsetMeters)
        {
            float clamped = Mathf.Clamp(offsetMeters, minHeightOffset, maxHeightOffset);
            if (Mathf.Approximately(HeightOffset, clamped)) return;

            HeightOffset = clamped;
            ApplyHeightOffset();
            SaveFloat(PrefHeightOffset, HeightOffset);

            HeightOffsetChanged?.Invoke(HeightOffset);
            onHeightOffsetChanged?.Invoke(HeightOffset);
        }

        public void SetTextScale(float scale)
        {
            float clamped = Mathf.Clamp(scale, minTextScale, maxTextScale);
            if (Mathf.Approximately(TextScale, clamped)) return;

            TextScale = clamped;
            SaveFloat(PrefTextScale, TextScale);

            TextScaleChanged?.Invoke(TextScale);
            onTextScaleChanged?.Invoke(TextScale);
        }

        public void SetHighContrastMode(bool enabled)
        {
            if (HighContrastMode == enabled) return;

            HighContrastMode = enabled;
            SaveBool(PrefHighContrast, HighContrastMode);

            HighContrastChanged?.Invoke(HighContrastMode);
            onHighContrastChanged?.Invoke(HighContrastMode);
        }

        public void SetSimplifiedTextMode(bool enabled)
        {
            if (SimplifiedTextMode == enabled) return;

            SimplifiedTextMode = enabled;
            SaveBool(PrefSimplifiedText, SimplifiedTextMode);

            SimplifiedTextChanged?.Invoke(SimplifiedTextMode);
            onSimplifiedTextChanged?.Invoke(SimplifiedTextMode);
        }

        public void ResetToDefaults()
        {
            MasterVolume = Mathf.Clamp01(defaultMasterVolume);
            HeightOffset = Mathf.Clamp(defaultHeightOffset, minHeightOffset, maxHeightOffset);
            TextScale = Mathf.Clamp(defaultTextScale, minTextScale, maxTextScale);
            HighContrastMode = defaultHighContrastMode;
            SimplifiedTextMode = defaultSimplifiedTextMode;

            if (saveToPlayerPrefs)
            {
                PlayerPrefs.SetFloat(PrefMasterVolume, MasterVolume);
                PlayerPrefs.SetFloat(PrefHeightOffset, HeightOffset);
                PlayerPrefs.SetFloat(PrefTextScale, TextScale);
                PlayerPrefs.SetInt(PrefHighContrast, HighContrastMode ? 1 : 0);
                PlayerPrefs.SetInt(PrefSimplifiedText, SimplifiedTextMode ? 1 : 0);
                PlayerPrefs.Save();
            }

            ApplyAll();
            NotifyAll();
        }

        private void LoadSettings()
        {
            if (!saveToPlayerPrefs)
            {
                MasterVolume = Mathf.Clamp01(defaultMasterVolume);
                HeightOffset = Mathf.Clamp(defaultHeightOffset, minHeightOffset, maxHeightOffset);
                TextScale = Mathf.Clamp(defaultTextScale, minTextScale, maxTextScale);
                HighContrastMode = defaultHighContrastMode;
                SimplifiedTextMode = defaultSimplifiedTextMode;
                return;
            }

            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolume, defaultMasterVolume));
            HeightOffset = Mathf.Clamp(
                PlayerPrefs.GetFloat(PrefHeightOffset, defaultHeightOffset),
                minHeightOffset,
                maxHeightOffset);
            TextScale = Mathf.Clamp(
                PlayerPrefs.GetFloat(PrefTextScale, defaultTextScale),
                minTextScale,
                maxTextScale);
            HighContrastMode = PlayerPrefs.GetInt(PrefHighContrast, defaultHighContrastMode ? 1 : 0) == 1;
            SimplifiedTextMode = PlayerPrefs.GetInt(PrefSimplifiedText, defaultSimplifiedTextMode ? 1 : 0) == 1;
        }

        private void ApplyAll()
        {
            ApplyMasterVolume();
            ApplyHeightOffset();
        }

        private void NotifyAll()
        {
            MasterVolumeChanged?.Invoke(MasterVolume);
            onMasterVolumeChanged?.Invoke(MasterVolume);

            HeightOffsetChanged?.Invoke(HeightOffset);
            onHeightOffsetChanged?.Invoke(HeightOffset);

            TextScaleChanged?.Invoke(TextScale);
            onTextScaleChanged?.Invoke(TextScale);

            HighContrastChanged?.Invoke(HighContrastMode);
            onHighContrastChanged?.Invoke(HighContrastMode);

            SimplifiedTextChanged?.Invoke(SimplifiedTextMode);
            onSimplifiedTextChanged?.Invoke(SimplifiedTextMode);
        }

        private void ApplyMasterVolume()
        {
            if (audioMixer != null && !string.IsNullOrEmpty(mixerVolumeParameter))
            {
                float dB = Mathf.Log10(Mathf.Clamp(MasterVolume, 0.0001f, 1f)) * 20f;
                audioMixer.SetFloat(mixerVolumeParameter, dB);
            }
            else
            {
                AudioListener.volume = MasterVolume;
            }
        }

        private void ResolveXROrigin()
        {
            if (xrOrigin == null)
            {
                xrOrigin = FindAnyObjectByType<XROrigin>(FindObjectsInactive.Include);
            }

            if (xrOrigin != null && !hasCapturedBaseHeight)
            {
                baseCameraYOffset = xrOrigin.CameraYOffset;
                hasCapturedBaseHeight = true;
            }
        }

        private void ApplyHeightOffset()
        {
            ResolveXROrigin();
            if (xrOrigin == null) return;

            if (xrOrigin.CurrentTrackingOriginMode == TrackingOriginModeFlags.Floor)
            {
                // In Floor mode, XROrigin ignores CameraYOffset and resets CameraFloorOffsetObject to 0,
                // so apply the player's comfort offset directly to CameraFloorOffsetObject.
                if (xrOrigin.CameraFloorOffsetObject != null)
                {
                    Transform offsetTransform = xrOrigin.CameraFloorOffsetObject.transform;
                    Vector3 localPos = offsetTransform.localPosition;
                    localPos.y = HeightOffset;
                    offsetTransform.localPosition = localPos;
                }
            }
            else
            {
                xrOrigin.CameraYOffset = baseCameraYOffset + HeightOffset;
            }
        }

        private void SaveFloat(string key, float value)
        {
            if (!saveToPlayerPrefs) return;
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
        }

        private void SaveBool(string key, bool value)
        {
            if (!saveToPlayerPrefs) return;
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
