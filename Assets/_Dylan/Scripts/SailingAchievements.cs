using System;
using System.Collections.Generic;
using Shared;
using UnityEngine;

namespace Dylan
{
    [DefaultExecutionOrder(-90)]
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
        [SerializeField] private Transform ship;
        [SerializeField] private GraphicalTutorialPanel.IconLayout icons;

        private static readonly Queue<string> pendingAchievements = new();
        private static SailingAchievements gameplayTracker;
        private double sailedDistance;
        private Vector3 previousPosition;
        private readonly Queue<(string Name, string Description)> notifications = new();
        private readonly GraphicalTutorialPanel.PanelStyle style = new();
        private GraphicalTutorialPanel activeNotification;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            pendingAchievements.Clear();
            gameplayTracker = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BeginSession()
        {
            if (FindAnyObjectByType<SailingAchievements>() != null || AchievementsManager.Instance != null) return;
            Instantiate(Resources.Load<GameObject>("Dylan/Sailing Achievements"));
        }

        internal static void Complete(string name)
        {
            var activeManager = AchievementsManager.Instance;
            if (activeManager == null) pendingAchievements.Enqueue(name);
            else if (activeManager.TryGetAchievementByName(name, out _)) activeManager.CompleteAchievement(name);
        }

        internal static void CompleteInDylanScene(string name)
        {
            if (gameplayTracker != null) gameplayTracker.manager.CompleteAchievement(name);
        }

        private void Start()
        {
            while (pendingAchievements.TryDequeue(out string achievement))
                manager.CompleteAchievement(achievement);
        }

        private void RecordDistance()
        {
            Vector3 position = ship.position;
            var world = Rishi.WorldGenerator.Instance;
            Vector3 movement = world != null
                ? world.WrapDelta(previousPosition, position)
                : Vector3.ProjectOnPlane(position - previousPosition, Vector3.up);
            previousPosition = position;

            double previous = sailedDistance;
            sailedDistance += movement.magnitude;
            foreach (var milestone in milestones)
                if (previous < milestone.Meters && sailedDistance >= milestone.Meters)
                    manager.CompleteAchievement(milestone.Name);
        }

        private void OnEnable()
        {
            manager.onAchieved.AddListener(QueueNotification);
            if (ship == null) return;

            previousPosition = ship.position;
            gameplayTracker = this;
        }

        private void OnDisable()
        {
            manager.onAchieved.RemoveListener(QueueNotification);
            if (gameplayTracker == this) gameplayTracker = null;
        }

        private void QueueNotification(string name, string description)
        {
            if (name is DishDefender or GullDown or FirstResponder or FireFireFire or IslandExplorer ||
                Array.Exists(milestones, milestone => milestone.Name == name))
                notifications.Enqueue((name, description));
        }

        private void LateUpdate()
        {
            if (ship != null) RecordDistance();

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
