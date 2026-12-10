using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace _Sharyq
{
    /// <summary>
    /// Fades a CanvasGroup in, holds, then fades out whenever Enqueue is called.
    /// Requests are queued so overlapping triggers play one after another.
    /// </summary>
    public class FadeInOnEvent : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField]
        private CanvasGroup canvasGroup;

        [Header("Timing")]
        [SerializeField]
        private float fadeDuration = 0.45f;
        [SerializeField]
        private float holdDuration = 1.5f;
        [SerializeField]
        private float gapBetweenNotifs = 0.1f;

        [Header("Optional")]
        [SerializeField]
        private AudioSource audioSource;
        [Tooltip("Invoked each time a queued item begins fading in.")]
        public UnityEvent onShow;

        private readonly Queue<Action> _queue = new Queue<Action>();
        private Coroutine _routine;

        public bool IsShowing => _routine != null;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (canvasGroup != null) canvasGroup.alpha = 0f;
        }

        private void OnDisable()
        {
            // Coroutines stop when the object is disabled, so reset state.
            _routine = null;
            _queue.Clear();
            if (canvasGroup != null) canvasGroup.alpha = 0f;
        }

        /// <summary>Queue a fade with no setup callback.</summary>
        public void Enqueue() => Enqueue(null);

        /// <summary>
        /// Queue a fade. onBegin runs right before this item fades in
        /// (use it to set text/icons so they match what is displayed).
        /// </summary>
        public void Enqueue(Action onBegin)
        {
            if (!isActiveAndEnabled)
            {
                Debug.LogWarning($"{nameof(FadeInOnEvent)} on {name} is inactive; request ignored.", this);
                return;
            }

            _queue.Enqueue(onBegin);
            if (_routine == null) _routine = StartCoroutine(ProcessQueue());
        }

        private IEnumerator ProcessQueue()
        {
            while (_queue.Count > 0)
            {
                Action onBegin = _queue.Dequeue();
                onBegin?.Invoke();
                onShow?.Invoke();

                if (audioSource != null) audioSource.Play();

                yield return Fade(0f, 1f);
                yield return new WaitForSecondsRealtime(holdDuration);
                yield return Fade(1f, 0f);
                yield return new WaitForSecondsRealtime(gapBetweenNotifs);
            }

            _routine = null;
        }

        private IEnumerator Fade(float from, float to)
        {
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }

            canvasGroup.alpha = to;
        }
    }
}