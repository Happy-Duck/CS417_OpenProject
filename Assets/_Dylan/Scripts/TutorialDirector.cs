using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Mode = Dylan.SteeringController.Mode;

namespace Dylan
{
    public sealed class TutorialDirector : MonoBehaviour
    {
        private sealed class Session
        {
            internal readonly Queue<string> Unlocks = new();
        }

        private static readonly Dictionary<string, Session> sessions = new();

        [SerializeField] private SteeringController steering;
        [SerializeField] private MapTable map;
        [SerializeField] private XRControls xrControls;
        [SerializeField] private SeagullSpawner seagullSpawner;
        [SerializeField] private SailingEvents sailingEvents;
        [SerializeField] private Transform head;
        [SerializeField] private GraphicalTutorialPopup approach;
        [SerializeField] private GraphicalTutorialPopup steeringTutorial;
        [SerializeField] private GraphicalTutorialPopup mapTutorial;
        [SerializeField] private GraphicalTutorialPopup seagullTutorial;
        [SerializeField] private GraphicalTutorialPanel.IconLayout notification;
        [SerializeField] private Material aimMaterial;

        private readonly InputActionMap clicks = new("Notification");
        private readonly GraphicalTutorialPanel.PanelStyle unlockStyle = new()
        {
            accent = new Color(0.3f, 0.9f, 0.68f),
            background = new Color(0.045f, 0.08f, 0.11f)
        };

        private readonly Queue<GraphicalTutorialPopup> lessons = new();
        private Session session;
        private GraphicalTutorialPopup activeTutorial;
        private GraphicalTutorialPanel activeNotification;
        private LineRenderer aimLine;
        private bool leftPressed;
        private bool rightPressed;
        private int tutorialClosedFrame = -1;

        internal bool ShowingTutorial { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSessions() => sessions.Clear();

        private void Awake()
        {
            string scene = gameObject.scene.path;
            if (!sessions.TryGetValue(scene, out session))
                sessions.Add(scene, session = new Session());

            sailingEvents.OnStationEntered.AddListener(StationEntered);

            const InputActionType button = InputActionType.Button;
            clicks.AddAction("Left", button, "<XRController>{LeftHand}/trigger")
                .performed += _ => leftPressed = true;
            clicks.AddAction("Right", button, "<XRController>{RightHand}/trigger")
                .performed += _ => rightPressed = true;

            aimLine = new GameObject("Notification Ray").AddComponent<LineRenderer>();
            aimLine.transform.SetParent(transform, false);
            aimLine.sharedMaterial = aimMaterial;
            aimLine.positionCount = 2;
            aimLine.startWidth = aimLine.endWidth = 0.004f;
            aimLine.startColor = aimLine.endColor = unlockStyle.accent;
            aimLine.enabled = false;
        }

        private void OnEnable()
        {
            sailingEvents.OnChaseStarted.AddListener(SeagullStartedChasing);
            sailingEvents.OnPortUnlocked.AddListener(PortUnlocked);
            clicks.Enable();
        }

        private void OnDisable()
        {
            sailingEvents.OnChaseStarted.RemoveListener(SeagullStartedChasing);
            sailingEvents.OnPortUnlocked.RemoveListener(PortUnlocked);
            clicks.Disable();
            leftPressed = rightPressed = false;
            if (aimLine != null) aimLine.enabled = false;
            SuspendNotification();
            if (activeTutorial != null) activeTutorial.Dismiss();
        }

        private void OnDestroy()
        {
            sailingEvents.OnStationEntered.RemoveListener(StationEntered);
            clicks.Dispose();
        }

        private void StationEntered(SteeringController source, Mode mode)
        {
            if (source != steering) return;
            if (mode == Mode.Map) QueueLesson(mapTutorial);
            else if (mode is Mode.Steering or Mode.HelmBraking) QueueLesson(steeringTutorial);
        }

        private void SeagullStartedChasing(SeagullSpawner source)
        {
            if (source == seagullSpawner) QueueLesson(seagullTutorial);
        }

        private void PortUnlocked(MapTable source, string port)
        {
            if (source == map) session.Unlocks.Enqueue(port);
        }

        internal void QueueLesson(GraphicalTutorialPopup lesson)
        {
            if (!lesson.HasShown && !lessons.Contains(lesson))
                lessons.Enqueue(lesson);
        }

        internal bool UpdateInput(Transform leftAim, Transform rightAim)
        {
            if (!isActiveAndEnabled) return false;
            bool leftClick = leftPressed, rightClick = rightPressed;
            leftPressed = rightPressed = false;
            aimLine.enabled = false;
            if (activeTutorial != null)
            {
                if (xrControls.IsShooting && !GraphicalTutorialPanel.ModalOpen) return false;
                var panel = activeTutorial.Panel;
                bool checkAim = xrControls.RigSuspended || leftClick || rightClick;
                return (checkAim && HandleAim(panel, leftAim, rightAim, leftClick, rightClick))
                    || ShowingTutorial || panel.ConfirmPressed;
            }
            if (Time.frameCount == tutorialClosedFrame) return true;

            Vector3 center = (steering.transform.position + map.transform.position) * 0.5f;
            Vector3 offset = head.position - center;
            offset.y = 0f;
            if (offset.sqrMagnitude <= approach.ShowDistance * approach.ShowDistance)
                QueueLesson(approach);

            if (GraphicalTutorialPanel.ModalOpen)
            {
                SuspendNotification();
                return false;
            }

            while (lessons.TryDequeue(out var popup))
            {
                if (!popup.TryShow(head, TutorialClosed)) continue;
                SuspendNotification();
                activeTutorial = popup;
                ShowingTutorial = popup.PausesGame;
                return true;
            }

            return UpdateNotification(leftAim, rightAim, leftClick, rightClick);
        }

        private void TutorialClosed()
        {
            activeTutorial = null;
            ShowingTutorial = false;
            tutorialClosedFrame = Time.frameCount;
        }

        private bool UpdateNotification(Transform leftAim, Transform rightAim,
            bool leftClick, bool rightClick)
        {
            if (activeNotification == null)
            {
                if (!session.Unlocks.TryPeek(out string port)) return false;
                string message = $"You unlocked {port}. Choose it on the map to sail back here.";
                activeNotification = GraphicalTutorialPanel.Create(transform, head,
                    new(0f, 0.37f, 1.22f), "", new[] { message }, notification, unlockStyle,
                    requireConfirm: false, pauseGame: false, lifetime: 4f,
                    onClosed: NotificationClosed);
            }

            return !xrControls.IsShooting &&
                HandleAim(activeNotification, leftAim, rightAim, leftClick, rightClick);
        }

        private void NotificationClosed(GraphicalTutorialPanel.CloseReason reason)
        {
            activeNotification = null;
            if (reason != GraphicalTutorialPanel.CloseReason.Interrupted)
                session.Unlocks.Dequeue();
        }

        private void SuspendNotification()
        {
            if (activeNotification != null) activeNotification.Dismiss();
        }

        private bool HandleAim(GraphicalTutorialPanel panel, Transform leftAim, Transform rightAim,
            bool leftClick, bool rightClick) =>
            HandleAim(panel, leftAim, leftClick) || HandleAim(panel, rightAim, rightClick);

        private bool HandleAim(GraphicalTutorialPanel panel, Transform aim, bool pressed)
        {
            var ray = new Ray(aim.position, aim.forward);
            if (!panel.TryHitButton(ray, out var point)) return false;

            if (pressed) panel.Advance();
            else if (!aimLine.enabled)
            {
                aimLine.SetPosition(0, ray.origin);
                aimLine.SetPosition(1, point);
            }
            aimLine.enabled = !pressed;
            return pressed;
        }
    }
}
