using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace _Sharyq
{
    public class FadeControl : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Timing")]
        [SerializeField] private float fadeDuration = 0.45f;

        [Header("Optional")]
        [SerializeField] private AudioSource audioSource;
        public UnityEvent onShow;

        private Coroutine _routine;

        public bool IsVisible => canvasGroup != null && canvasGroup.alpha > 0f;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (canvasGroup != null) canvasGroup.alpha = 0f;
        }

        private void OnDisable()
        {
            _routine = null;
            if (canvasGroup != null) canvasGroup.alpha = 0f;
        }

        public void FadeIn()
        {
            if (!CanFade()) return;

            onShow?.Invoke();
            if (audioSource != null) audioSource.Play();

            StartFade(1f);
        }

        public void FadeOut()
        {
            if (!CanFade()) return;

            StartFade(0f);
        }

        private bool CanFade()
        {
            if (isActiveAndEnabled && canvasGroup != null) return true;

            Debug.LogWarning($"{nameof(FadeControl)} on {name} is inactive or missing a CanvasGroup; request ignored.", this);
            return false;
        }

        private void StartFade(float target)
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(FadeRoutine(target));
        }

        private IEnumerator FadeRoutine(float target)
        {
            float from = canvasGroup.alpha;
            float duration = fadeDuration * Mathf.Abs(target - from);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(from, target, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            canvasGroup.alpha = target;
            _routine = null;
        }
    }
}