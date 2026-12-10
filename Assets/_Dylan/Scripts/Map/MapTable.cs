using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dylan
{
    public sealed class MapTable : MonoBehaviour
    {
        private const float StickRelease = 0.25f;
        private const float StickPress = 0.55f;

        [SerializeField] private XRControls xrControls;
        [Header("References")]
        [SerializeField] private SailingEvents sailingEvents;
        [SerializeField] private ShipAutopilot autopilot;
        [SerializeField] private GameObject mapHUD;
        [SerializeField] private Camera mapCamera;
        [SerializeField] private Transform playerHead;
        [SerializeField] private RectTransform mapViewport;
        [SerializeField] private List<PortLabel> portLabels = new();
        [SerializeField] private CanvasGroup confirmHint;

        [Header("Map Camera")]
        [SerializeField, Min(1f)] private float startingHeight = 24f;
        [SerializeField, Min(1f)] private float minimumHeight = 12f;
        [SerializeField, Min(1f)] private float maximumHeight = 45f;
        [SerializeField, Min(0f)] private float zoomSpeed = 14f;
        [SerializeField, Min(0f)] private float panSpeed = 18f;

        [Serializable]
        private struct PortLabel
        {
            public PortDiscovery discovery;
            public MapPortIcon icon;
            public RectTransform label;

            public Transform Anchor => discovery.transform;
        }

        [Header("Input")]
        private InputAction pan;
        private InputAction zoomOut;
        private InputAction zoomIn;
        private InputAction close;
        private InputAction selectPort;
        private InputAction confirmPort;
        [Header("UI Elements")]
        private TMP_Text confirmLabel;
        private float startingSize;
        private float openingHeadHeight;
        private float height;
        private int selectedPort = -1;
        private bool stickReady;

        internal bool CloseRequested => close.triggered;
        internal int PortCount => portLabels.Count;

        void Awake()
        {
            var mapActions = xrControls.MapActions;
            pan = mapActions.FindAction("Pan", true);
            zoomOut = mapActions.FindAction("Zoom Out", true);
            zoomIn = mapActions.FindAction("Zoom In", true);
            close = mapActions.FindAction("Close Map", true);
            selectPort = mapActions.FindAction("Select Port", true);
            confirmPort = mapActions.FindAction("Confirm Port", true);
            confirmLabel = confirmHint.GetComponentInChildren<TMP_Text>(true);
            startingSize = mapCamera.orthographicSize;

            for (int i = 0; i < portLabels.Count; i++)
                portLabels[i].discovery.AssignId(i + 1);
        }

        void OnEnable() => sailingEvents.OnPortDiscovered.AddListener(NotifyPortUnlock);

        void OnDisable()
        {
            sailingEvents.OnPortDiscovered.RemoveListener(NotifyPortUnlock);
            if (mapCamera && mapHUD) Close();
        }

        internal void AddPort(PortDiscovery port)
        {
            var label = Instantiate(portLabels[0].label, mapViewport);
            label.name = $"{port.name} Label";
            label.gameObject.SetActive(false);
            label.GetComponent<TMP_Text>().text = port.name;
            var icon = port.GetComponentInChildren<MapPortIcon>();
            if (mapCamera.enabled) icon.SetZoom(height / startingHeight);

            portLabels.Add(new PortLabel { discovery = port, icon = icon, label = label });
            port.AssignId(PortCount);
        }

        private void NotifyPortUnlock(PortDiscovery discovery)
        {
            foreach (var port in portLabels)
            {
                if (port.discovery != discovery) continue;
                sailingEvents.OnPortUnlocked.Invoke(this, port.label.GetComponent<TMP_Text>().text);
                return;
            }
        }

        internal void UpdateInput()
        {
            UpdateCamera();
            UpdatePortSelection();
            if (confirmPort.triggered && selectedPort >= 0)
                autopilot.SelectPort(portLabels[selectedPort].discovery);
        }

        private void UpdateCamera()
        {
            Vector2 move = pan.ReadValue<Vector2>();
            float zoom = zoomOut.ReadValue<float>() - zoomIn.ReadValue<float>();
            if (move == Vector2.zero && zoom == 0f) return;

            height = Mathf.Clamp(
                height + zoom * zoomSpeed * Time.deltaTime, 
                minimumHeight, maximumHeight
            );
            Vector3 position = mapCamera.transform.position + 
                new Vector3(move.x, 0f, move.y) * panSpeed * Time.deltaTime;
            UpdateView(position);
        }

        internal void Open()
        {
            selectedPort = -1;
            stickReady = selectPort.ReadValue<Vector2>().magnitude <= StickRelease;
            openingHeadHeight = playerHead.position.y;
            height = Mathf.Clamp(startingHeight, minimumHeight, maximumHeight);
            mapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            UpdateView(playerHead.position);

            mapCamera.enabled = true;
            mapHUD.SetActive(true);
            UpdatePortDisplay();
        }

        internal void Close()
        {
            mapCamera.enabled = false;
            mapHUD.SetActive(false);
        }

        private void UpdateView(Vector3 position)
        {
            position.y = openingHeadHeight + height;
            mapCamera.transform.position = position;
            float ratio = height / startingHeight;
            mapCamera.orthographicSize = startingSize * ratio;
            foreach (var port in portLabels) port.icon.SetZoom(ratio);
        }

        private void UpdatePortSelection()
        {
            Vector2 stick = selectPort.ReadValue<Vector2>();
            float strength = stick.magnitude;
            if (strength <= StickRelease) stickReady = true;
            if (!stickReady || strength < StickPress) return;
            stickReady = false;

            float axis = Mathf.Abs(stick.x) >= Mathf.Abs(stick.y) ? stick.x : -stick.y;
            int step = axis > 0f ? 1 : -1;
            int count = portLabels.Count;
            int index = selectedPort < 0 && step < 0 ? 0 : selectedPort;
            for (int i = 0; i < count; i++)
            {
                index = (index + step + count) % count;
                var port = portLabels[index];
                if (!port.discovery.IsDiscovered) continue;
                selectedPort = index;
                RevealPort(port.icon.SelectionOutline);
                return;
            }
        }

        private void RevealPort(SpriteRenderer icon)
        {
            Rect area = mapViewport.rect;
            Rect frame = ProjectIcon(icon);
            Vector2 margin = frame.size * 0.5f + Vector2.one * 2f;
            Vector2 visibleCenter = new(
                Mathf.Clamp(frame.center.x, area.xMin + margin.x, area.xMax - margin.x),
                Mathf.Clamp(frame.center.y, area.yMin + margin.y, area.yMax - margin.y)
            );
            Vector2 offset = frame.center - visibleCenter;
            if (offset == Vector2.zero) return;

            Vector3 origin = new(0.5f, 0.5f, mapCamera.nearClipPlane);
            Vector3 viewportOffset = new(offset.x / area.width, offset.y / area.height, 0f);
            Vector3 move = mapCamera.ViewportToWorldPoint(origin + viewportOffset)
                - mapCamera.ViewportToWorldPoint(origin);
            UpdateView(mapCamera.transform.position + move);
        }

        private Vector2 ToMapPoint(Vector3 world)
        {
            Rect area = mapViewport.rect;
            return area.min + Vector2.Scale((Vector2)mapCamera.WorldToViewportPoint(world), area.size);
        }

        private Rect ProjectIcon(SpriteRenderer icon)
        {
            Bounds bounds = icon.bounds;
            Vector2 min = ToMapPoint(bounds.min);
            Vector2 max = ToMapPoint(bounds.max);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        internal void UpdatePortDisplay()
        {
            Rect area = mapViewport.rect;
            Transform activePort = autopilot.ActivePort;
            for (int i = 0; i < portLabels.Count; i++)
            {
                var port = portLabels[i];
                bool discovered = port.discovery.IsDiscovered;
                bool selected = discovered && i == selectedPort;
                bool destination = discovered && port.Anchor == activePort;
                port.icon.Sprite.enabled = discovered;
                port.icon.SelectionOutline.enabled = selected && !destination;
                port.icon.DestinationOutline.enabled = destination;
                if (!discovered)
                {
                    if (i == selectedPort) selectedPort = -1;
                    port.label.gameObject.SetActive(false);
                    continue;
                }

                var sprite = destination ? port.icon.DestinationOutline
                    : selected ? port.icon.SelectionOutline : port.icon.Sprite;
                Rect icon = ProjectIcon(sprite);
                Vector2 point = icon.center;
                bool visible = area.Contains(point);
                port.label.gameObject.SetActive(visible);
                if (!visible) continue;

                Vector2 halfLabel = port.label.rect.size * 0.5f;
                float offset = halfLabel.y + Mathf.Max(18f, icon.height * 0.5f + 6f);
                float y = point.y + offset;
                if (y > area.yMax - halfLabel.y) y = point.y - offset;
                port.label.anchoredPosition = new Vector2(
                    Mathf.Clamp(point.x, area.xMin + halfLabel.x, area.xMax - halfLabel.x),
                    Mathf.Clamp(y, area.yMin + halfLabel.y, area.yMax - halfLabel.y)
                );
            }

            bool hasSelection = selectedPort >= 0;
            bool selectedDestination = hasSelection && portLabels[selectedPort].Anchor == activePort;
            confirmHint.alpha = hasSelection ? 1f : 0.35f;
            confirmLabel.text = !hasSelection || activePort == null ? "Sail to Port"
                : selectedDestination ? "Stop Autopilot" : "Change Destination";
        }
    }
}
