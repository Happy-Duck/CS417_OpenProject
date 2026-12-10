using System.Collections.Generic;
using Shared;
using UnityEngine;

namespace Dylan
{
    public class SailingAchievements : MonoBehaviour
    {
        internal const string DishDefender = "Dish Defender";
        internal const string GullDown = "Gull Down";
        internal const string FirstResponder = "First Responder";
        internal const string FireFireFire = "Fire, Fire, Fire";
        internal const string IslandExplorer = "Island Explorer";

        private static readonly (double Meters, string Name)[] milestones =
        {
            (500, "Maiden Voyage"),
            (2500, "Seasoned Skipper"),
            (5000, "Master Mariner")
        };

        [SerializeField] private AchievementsManager manager;
        [SerializeField] private GraphicalTutorialPanel.IconLayout icons;

        private static readonly Queue<string> pendingAchievements = new();
        private static double sailedDistance;
        private readonly Queue<(string Name, string Description)> notifications = new();
        private readonly GraphicalTutorialPanel.PanelStyle style = new();
        private GraphicalTutorialPanel activeNotification;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            pendingAchievements.Clear();
            sailedDistance = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BeginSession()
        {
            if (FindAnyObjectByType<SailingAchievements>() != null) return;   // already in scene
            if (FindAnyObjectByType<AchievementsManager>() != null) return;   // scene has its own manager
            Instantiate(Resources.Load<GameObject>("Dylan/Sailing Achievements"));
        }

        internal static void Complete(string name)
        {
            var activeManager = FindAnyObjectByType<AchievementsManager>();
            if (activeManager == null) pendingAchievements.Enqueue(name);
            else if (activeManager.TryGetAchievementByName(name, out _)) activeManager.CompleteAchievement(name);
        }

        private void Start()
        {
            while (pendingAchievements.TryDequeue(out string achievement))
                manager.CompleteAchievement(achievement);
        }

        internal static void RecordDistance(float meters)
        {
            double previous = sailedDistance;
            sailedDistance += meters;
            foreach (var milestone in milestones)
                if (previous < milestone.Meters && sailedDistance >= milestone.Meters)
                    Complete(milestone.Name);
        }

        private void OnEnable() => manager.onAchieved.AddListener(QueueNotification);
        private void OnDisable() => manager.onAchieved.RemoveListener(QueueNotification);

        private void QueueNotification(string name, string description) =>
            notifications.Enqueue((name, description));

        private void LateUpdate()
        {
            if (activeNotification != null || GraphicalTutorialPanel.ModalOpen ||
                !notifications.TryPeek(out var notification)) return;

            var camera = Camera.main;
            if (camera == null) return;

            activeNotification = GraphicalTutorialPanel.Create(camera.transform, camera.transform,
                new Vector3(0f, -0.34f, 1.22f), notification.Name, new[] { notification.Description },
                icons, style, requireConfirm: false, pauseGame: false, lifetime: 4f,
                onClosed: _ => activeNotification = null);
            notifications.Dequeue();
        }
    }
}
