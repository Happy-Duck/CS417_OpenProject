using UnityEngine;
using Shared;

namespace Alyssa
{
    public class AchievementToast : MonoBehaviour
    {
        public float seconds = 5f;
        public float distance = 1.2f;
        public float characterSize = 0.008f;
        public TutorialPanel.PanelStyle style = new TutorialPanel.PanelStyle();
        public AudioClip clip;

        [Header("Trophy (optional)")]
        public GameObject trophyPrefab;
        public Transform trophyShelf;
        public Vector3 trophySpacing = new Vector3(0.15f, 0f, 0f);

        AchievementsManager hooked;
        int trophies;

        void Start()
        {
            hooked = AchievementsManager.Instance;
            if (hooked == null)
            {
                Debug.LogWarning("AchievementToast: no AchievementsManager in the scene", this);
                return;
            }
            hooked.onAchieved.AddListener(Show);
        }

        void OnDestroy()
        {
            if (hooked != null) hooked.onAchieved.RemoveListener(Show);
        }

        void Show(string achievementName, string description)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 flat = cam.transform.forward;
                flat.y = 0f;
                if (flat.sqrMagnitude < 0.01f) flat = Vector3.forward;

                GameObject anchor = new GameObject("AchievementAnchor");
                anchor.transform.position = cam.transform.position + flat.normalized * distance + Vector3.down * 0.1f;
                Destroy(anchor, seconds + 1f);

                TutorialPanel.Create("Achievement unlocked",
                    new[] { "<b>" + achievementName + "</b>\n" + description },
                    anchor.transform, Vector3.zero, false, seconds, characterSize, style, null);

                if (clip != null) AudioSource.PlayClipAtPoint(clip, cam.transform.position);
            }

            if (trophyPrefab != null && trophyShelf != null)
            {
                GameObject t = Instantiate(trophyPrefab, trophyShelf);
                t.transform.localPosition = trophySpacing * trophies;
                t.transform.localRotation = Quaternion.identity;
                trophies++;
            }
        }
    }
}