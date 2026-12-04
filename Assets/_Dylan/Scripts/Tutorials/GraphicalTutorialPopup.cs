using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dylan
{
    public sealed class GraphicalTutorialPopup : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] private string title;
        [SerializeField, TextArea] private string message;
        [SerializeField, TextArea] private string[] pages = Array.Empty<string>();
        [SerializeField, Min(0f)] private float showDistance = 3f;
        [SerializeField] private bool requireConfirm = true;
        [SerializeField] private bool pauseGame;
        [SerializeField] private float hideAfterSeconds = 6f;
        [SerializeField] private Vector3 offset = new(0f, 0.025f, 1.24f);
        [SerializeField] private GraphicalTutorialPanel.IconLayout iconLayout = new();
        [SerializeField] private GraphicalTutorialPanel.PanelStyle style = new();
        [SerializeField] private SailingEvents sailingEvents;
        [SerializeField] private XRControls xrControls;

        private static readonly HashSet<string> seen = new();
        private GraphicalTutorialPanel panel;
        private string Id => string.IsNullOrEmpty(id) ? name : id;

        internal float ShowDistance => showDistance;
        internal bool PausesGame => pauseGame;
        internal GraphicalTutorialPanel Panel => panel;
        internal bool HasShown => seen.Contains(Id);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSeen() => seen.Clear();

        public bool TryShow(Transform view, Action onClosed = null)
        {
            if (!isActiveAndEnabled || HasShown) return false;
            if ((requireConfirm || pauseGame) && GraphicalTutorialPanel.ModalOpen) return false;
            string[] content = pages.Length == 0 ? new[] { message } : pages;
            seen.Add(Id);
            bool paused = pauseGame;
            panel = GraphicalTutorialPanel.Create(transform, view, offset, title, content,
                iconLayout, style, requireConfirm, paused, hideAfterSeconds, reason =>
                {
                    panel = null;
                    if (paused) xrControls.ResumeAfterTutorial();
                    onClosed?.Invoke();
                    if (reason == GraphicalTutorialPanel.CloseReason.Confirmed)
                        sailingEvents.OnTutorialConfirmed.Invoke(this);
                });
            if (paused) xrControls.PauseForTutorial();
            return true;
        }

        public void Dismiss()
        {
            if (panel != null) panel.Dismiss();
        }

        private void OnDisable() => Dismiss();
    }
}
