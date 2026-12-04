using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Dylan
{
    public sealed class GraphicalTutorialPanel : MonoBehaviour
    {
        [Serializable]
        public sealed class PanelStyle
        {
            public Color background = new(0.07f, 0.09f, 0.14f, 0.95f);
            public Color accent = new(1f, 0.82f, 0.2f, 1f);
            public Color textColor = Color.white;
            public Color buttonTextColor = new(0.07f, 0.09f, 0.14f, 1f);
            public int maxCharsPerLine = 32;
            public string nextLabel = "Next";
            public string confirmLabel = "Got it";
        }

        [Serializable]
        public sealed class IconLayout
        {
            public RectTransform diagram;
            public Texture2D confirmIcon;
            public Texture2D dismissIcon;
            public Material imageMaterial;
            public TMP_FontAsset font;
            public Material textMaterial;
        }

        internal enum CloseReason { Interrupted, Confirmed, TimedOut }

        private const float Padding = 22f;
        private const float DefaultWidth = 600f;

        private RectTransform root, buttonArea;
        private CanvasGroup canvasGroup;
        private TMP_Text body, confirmLabel;
        private string confirmPrefix;
        private IconLayout icons;
        private PanelStyle style;
        private Transform view;
        private Vector3 offset;
        private string[] pages;
        private int page;
        private bool modal, ownsPause;
        private float closeAt;
        private XRSimpleInteractable confirmButton;
        private int lastAdvanceFrame = -1;
        private InputAction confirmAction;
        private CloseReason? closing;
        private Action<CloseReason> onClosed;

        internal static bool ModalOpen => Alyssa.TutorialPanel.ModalOpen;
        internal bool ConfirmPressed => lastAdvanceFrame == Time.frameCount;

        internal static GraphicalTutorialPanel Create(Transform parent, Transform view,
            Vector3 offset, string title, string[] pages, IconLayout icons, PanelStyle style,
            bool requireConfirm, bool pauseGame, float lifetime, Action<CloseReason> onClosed)
        {
            var card = new GameObject("Graphical Tutorial Panel", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasGroup));
            card.transform.SetParent(parent, false);
            var panel = card.AddComponent<GraphicalTutorialPanel>();
            panel.root = (RectTransform)card.transform;
            panel.root.localScale = Vector3.one * 0.001f;
            var canvas = card.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 150;
            panel.canvasGroup = card.GetComponent<CanvasGroup>();
            panel.canvasGroup.alpha = 0f;
            panel.canvasGroup.blocksRaycasts = false;
            panel.view = view;
            panel.offset = offset;
            panel.icons = icons;
            panel.style = style;
            panel.onClosed = onClosed;
            panel.modal = requireConfirm || pauseGame;
            if (panel.modal)
            {
                panel.confirmAction = new InputAction(type: InputActionType.Button,
                    binding: "<XRController>{RightHand}/primaryButton");
                panel.confirmAction.performed += _ => panel.Advance();
                Alyssa.TutorialPanel.ModalCount++;
            }
            panel.pages = pages is { Length: > 0 } ? pages : new[] { "" };
            if (!panel.modal) panel.pages = new[] { string.Join("\n", panel.pages) };
            panel.closeAt = !panel.modal && lifetime > 0f
                ? Time.time + lifetime : float.PositiveInfinity;
            panel.Build(title);
            panel.ShowPage();
            panel.transform.SetPositionAndRotation(view.TransformPoint(offset), view.rotation);
            if (pauseGame)
            {
                panel.ownsPause = true;
                Time.timeScale = 0f;
            }
            panel.confirmAction?.Enable();
            return panel;
        }

        private void Build(string title)
        {
            bool notification = !modal && icons.dismissIcon != null;
            float width = notification || icons.diagram == null
                ? DefaultWidth : icons.diagram.rect.width + Padding * 2f;
            var border = DrawImage("Panel Border", null, style.accent, 0f, 0f, width, 0f);
            var background = DrawImage("Panel Background", null, style.background,
                2f, 2f, width - 4f, 0f);
            RectTransform diagram = null;
            if (icons.diagram != null)
            {
                diagram = Instantiate(icons.diagram, root, false);
                diagram.name = icons.diagram.name;
            }

            float height = notification
                ? BuildNotification(width, diagram)
                : BuildLesson(width, title, diagram);
            root.sizeDelta = border.sizeDelta = new Vector2(width, height);
            background.sizeDelta = root.sizeDelta - Vector2.one * 4f;
        }

        private float BuildNotification(float width, RectTransform diagram)
        {
            const float edge = 12f, buttonSize = 42f, gap = 14f;
            float textX = diagram == null ? edge : edge + diagram.rect.width + gap;
            float textHeight = BuildBody(textX, 0f, width - textX - buttonSize - edge - gap, 25f);
            float diagramHeight = diagram == null ? 0f : diagram.rect.height;
            float height = Mathf.Max(buttonSize, textHeight, diagramHeight) + edge * 2f;
            if (diagram != null) Place(diagram, edge, (height - diagram.rect.height) / 2f);
            Place(body.rectTransform, textX, (height - textHeight) / 2f);
            buttonArea = DrawImage("Dismiss", icons.dismissIcon, style.textColor,
                width - edge - buttonSize, (height - buttonSize) / 2f, buttonSize, buttonSize);
            buttonArea.GetComponent<RawImage>().uvRect = new Rect(0.36f, 0f, 0.66f, 0.66f);
            return height;
        }

        private float BuildLesson(float width, string title, RectTransform diagram)
        {
            float contentWidth = width - Padding * 2f;
            float y = Padding;
            if (!string.IsNullOrEmpty(title))
            {
                DrawText("Title", title, 35f, style.accent, Padding, y, contentWidth, 43f);
                y += 51f;
            }
            if (diagram != null)
            {
                Place(diagram, Padding, y);
                y += diagram.rect.height;
            }
            if (Array.Exists(pages, text => !string.IsNullOrWhiteSpace(text)))
            {
                if (diagram != null) y += 17f;
                y += BuildBody(Padding, y, contentWidth, 27f);
            }
            if (modal)
            {
                const float footerWidth = 153f, footerHeight = 42f;
                float x = width - Padding - footerWidth;
                y += 15f;
                buttonArea = DrawImage("Confirm Background", null, new Color(0.16f, 0.22f, 0.28f),
                    x, y, footerWidth, footerHeight);
                float labelX = 8f;
                confirmPrefix = "A · ";
                if (icons.confirmIcon != null)
                {
                    DrawImage("Confirm A", icons.confirmIcon, Color.white,
                        x + 8f, y + 4f, 34f, 34f);
                    labelX = 44f;
                    confirmPrefix = "· ";
                }
                confirmLabel = DrawText("Confirm", "", 23f, style.accent, x + labelX, y,
                    footerWidth - labelX, footerHeight);
                var collider = buttonArea.gameObject.AddComponent<BoxCollider>();
                collider.center = buttonArea.rect.center;
                collider.size = new Vector3(footerWidth, footerHeight, 16f);
                confirmButton = buttonArea.gameObject.AddComponent<XRSimpleInteractable>();
                confirmButton.selectEntered.AddListener(_ => Advance());
                y += footerHeight;
            }
            return y + Padding;
        }

        private float BuildBody(float x, float y, float width, float fontSize)
        {
            body = DrawText("Body", "", fontSize, style.textColor, x, y, width, 0f);
            body.alignment = TextAlignmentOptions.TopLeft;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.richText = false;
            float height = 0f;
            foreach (string text in pages)
                height = Mathf.Max(height, body.GetPreferredValues(text, width, Mathf.Infinity).y);
            height = Mathf.Ceil(height);
            body.rectTransform.sizeDelta = new Vector2(width, height);
            return height;
        }

        private void ShowPage()
        {
            if (body != null) body.text = pages[page];
            if (modal)
                confirmLabel.text = confirmPrefix +
                    (page == pages.Length - 1 ? style.confirmLabel : style.nextLabel);
        }

        internal void Advance()
        {
            if (closing.HasValue || ConfirmPressed) return;
            lastAdvanceFrame = Time.frameCount;
            if (page == pages.Length - 1) Close(CloseReason.Confirmed);
            else
            {
                page++;
                ShowPage();
            }
        }

        private void Update()
        {
            if (!closing.HasValue && Time.time >= closeAt) Close(CloseReason.TimedOut);
            transform.SetPositionAndRotation(view.TransformPoint(offset), view.rotation);
            float fadeTime = closing.HasValue ? (modal ? 0.15f : 0.35f) : 0.18f;
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, closing.HasValue ? 0f : 1f,
                Time.unscaledDeltaTime / fadeTime);
            if (closing.HasValue && canvasGroup.alpha == 0f) Dismiss();
        }

        internal bool TryHitButton(Ray ray, out Vector3 point)
        {
            point = default;
            if (buttonArea == null || closing.HasValue || canvasGroup.alpha < 0.25f) return false;
            var plane = new Plane(buttonArea.forward, buttonArea.position);
            if (!plane.Raycast(ray, out float distance)) return false;
            point = ray.GetPoint(distance);
            return buttonArea.rect.Contains(buttonArea.InverseTransformPoint(point));
        }

        internal void Dismiss() => gameObject.SetActive(false);

        private void Close(CloseReason reason)
        {
            if (closing.HasValue) return;
            closing = reason;
            if (!modal) return;

            Alyssa.TutorialPanel.ModalCount--;
            if (ownsPause)
            {
                ownsPause = false;
                Time.timeScale = 1f;
            }
            confirmAction.Disable();
            if (confirmButton != null)
            {
                confirmButton.enabled = false;
                confirmButton.GetComponent<BoxCollider>().enabled = false;
            }
            NotifyClosed();
        }

        private void OnDisable()
        {
            Close(CloseReason.Interrupted);
            NotifyClosed();
            Destroy(gameObject);
        }

        private void OnDestroy() => confirmAction?.Dispose();

        private void NotifyClosed()
        {
            var closed = onClosed;
            onClosed = null;
            closed?.Invoke(closing.Value);
        }

        private RectTransform DrawImage(string name, Texture texture, Color color,
            float x, float y, float width, float height)
        {
            var image = AddGraphic<RawImage>(name, x, y, width, height);
            image.material = icons.imageMaterial;
            image.texture = texture != null ? texture : Texture2D.whiteTexture;
            image.color = color;
            return image.rectTransform;
        }

        private TMP_Text DrawText(string name, string text, float size, Color color,
            float x, float y, float width, float height)
        {
            var label = AddGraphic<TextMeshProUGUI>(name, x, y, width, height);
            label.font = icons.font;
            label.fontSharedMaterial = icons.textMaterial;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        private T AddGraphic<T>(string name, float x, float y, float width, float height)
            where T : Graphic
        {
            var child = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)child.transform;
            rect.SetParent(root, false);
            Place(rect, x, y);
            rect.sizeDelta = new Vector2(width, height);
            var graphic = child.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        private static void Place(RectTransform rect, float x, float y)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
        }
    }
}
