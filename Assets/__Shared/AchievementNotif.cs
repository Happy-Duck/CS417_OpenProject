using System.Collections;
using System.Collections.Generic;
using Alyssa;
using UnityEngine;

namespace Shared
{
    /// <summary>
    /// Displays a notification whenever AchievementsManager.onAchieved triggers, as one of the tutorial panels
    /// (TutorialPanel), riding on this object: BillboardFollow keeps it in front of the player.
    /// setup achievement queue incase stuff triggers in parrallel
    /// </summary>
    public class AchievementNotif : MonoBehaviour
    {
        [Header("Look")]
        [SerializeField]
        private TutorialPanel.PanelStyle style = new TutorialPanel.PanelStyle();
        [SerializeField]
        private float characterSize = 0.009f;

        [Header("Timing")]
        [SerializeField]
        private float holdDuration = 3.5f;
        [SerializeField]
        private float gapBetweenNotifs = 0.25f;

        private AudioSource _audioSource;

        private struct NotificationInfo
        {
            public string Name;
            public string Description;
        }

        private readonly Queue<NotificationInfo> _achievementQueue = new Queue<NotificationInfo>();
        private bool _isShowing;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
        }

        private void Start()
        {
            if (AchievementsManager.Instance == null)
            {
                Debug.LogWarning("Achievement Manager not Found", this);
                return;
            }
            AchievementsManager.Instance.onAchieved.AddListener(Enqueue);
        }

        private void OnDestroy()
        {
            if (AchievementsManager.Instance != null)
                AchievementsManager.Instance.onAchieved.RemoveListener(Enqueue);
        }

        private void Enqueue(string achievementName, string description)
        {
            _achievementQueue.Enqueue(new NotificationInfo { Name = achievementName, Description = description });
            if (!_isShowing) StartCoroutine(ProcessQueue());
        }

        private IEnumerator ProcessQueue()
        {
            _isShowing = true;

            while (_achievementQueue.Count > 0)
            {
                NotificationInfo notificationInfo = _achievementQueue.Dequeue();

                if (_audioSource != null)
                    _audioSource.Play();

                TutorialPanel panel = TutorialPanel.Create("Unlocked: " + notificationInfo.Name,
                    new[] { notificationInfo.Description }, transform, Vector3.zero, false, 0f, characterSize, style, null);
                yield return new WaitForSecondsRealtime(holdDuration);
                if (panel != null) panel.Dismiss();
                yield return new WaitForSecondsRealtime(gapBetweenNotifs);
            }

            _isShowing = false;
        }
    }
}
