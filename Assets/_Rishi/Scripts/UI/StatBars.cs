using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Rishi {
	// World-space bars for an object's InstanceStats. Builds its own canvas, so no bar prefab is needed
	// (idea from my MP2 StatDisplay). Shows right after a stat changes, and for the one statted thing the
	// player is looking at within reach, so walking through a grove or a village doesn't stack a pile of bars.
	public class StatBars : MonoBehaviour {

		[SerializeField] InstanceStats stats;
		[Tooltip("Empty = show every stat.")]
		[SerializeField] List<string> onlyShow = new List<string>();
		[SerializeField] float heightAbove = 0.35f;
		[SerializeField] float showDistance = 3.5f;
		[SerializeField] float showAfterChange = 3f;
		[Tooltip("A change only pops the bars within this distance (m): you see the barrel you just shot, not every palm on the island.")]
		[SerializeField] float changeShowDistance = 20f;
		[SerializeField] float canvasScale = 0.0025f;

		// how far off the line of sight something can be and still count as "looked at" (degrees)
		private const float LookCone = 50f;
		private static readonly List<StatBars> live = new List<StatBars>();
		private static StatBars focus;
		private static int focusFrame = -1;

		private class Row {
			public InstanceStat stat;
			public RectTransform fill;
			public TextMeshProUGUI label;
		}

		private GameObject canvasObject;
		private readonly List<Row> rows = new List<Row>();
		private float topOffset;
		private float lastChange = -999f;
		private Transform cam;
		// frame each stat last changed on, to tell one-off changes from a stat creeping every frame
		private readonly Dictionary<string, int> changedOnFrame = new Dictionary<string, int>();

		public void Configure(InstanceStats target, params string[] statNames) {
			stats = target;
			onlyShow = new List<string>(statNames);
		}

		void Start() {
			if (stats == null) stats = GetComponent<InstanceStats>();
			if (stats == null) return;
			stats.OnStatChanged += HandleChanged;
			topOffset = MeasureTop() + heightAbove;
			Build();
			canvasObject.SetActive(false);
		}

		void OnEnable() {
			live.Add(this);
		}

		// the canvas isn't our child (so it doesn't tilt with us): hide it ourselves, or it would stay
		// frozen in the air when the island parks its props or this object is switched off
		void OnDisable() {
			live.Remove(this);
			if (focus == this) focus = null;
			if (canvasObject != null) canvasObject.SetActive(false);
		}

		void OnDestroy() {
			if (stats != null) stats.OnStatChanged -= HandleChanged;
			if (canvasObject != null) Destroy(canvasObject);
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() {
			live.Clear();
			focus = null;
			focusFrame = -1;
		}

		// the statted thing within reach that's closest to the middle of the view, worked out once per frame
		private static StatBars Focus(Transform eye) {
			if (focusFrame == Time.frameCount) return focus;
			focusFrame = Time.frameCount;
			focus = null;
			float best = float.MaxValue;
			foreach (StatBars bars in live) {
				if (bars.canvasObject == null) continue;
				Vector3 to = bars.transform.position + Vector3.up * (bars.topOffset * 0.5f) - eye.position;
				float distance = to.magnitude;
				if (distance > bars.showDistance) continue;
				float angle = Vector3.Angle(eye.forward, to);
				if (angle > LookCone) continue;
				// mostly how centered it is, a little how close
				float score = angle + distance * 4f;
				if (score < best) {
					best = score;
					focus = bars;
				}
			}
			return focus;
		}

		// One-off changes (a hit, a harvest, a reset) pop the bars. A stat that creeps every frame (regrowth,
		// ripeness, a villager's awareness while they watch you) doesn't, unless it jumps in one go. Judging by
		// frames rather than by size keeps this the same at 72 fps on Quest and 240 fps in the Editor.
		private void HandleChanged(string name, float oldValue, float newValue) {
			float delta = Mathf.Abs(newValue - oldValue);
			bool creeping = changedOnFrame.TryGetValue(name, out int frame) && Time.frameCount - frame <= 2;
			changedOnFrame[name] = Time.frameCount;
			InstanceStat stat = stats.Find(name, false);
			float range = stat != null ? Mathf.Max(0.01f, stat.max - stat.min) : 100f;
			if (delta > 0.5f && (!creeping || delta > range * 0.1f)) lastChange = Time.time;
		}

		private float MeasureTop() {
			Renderer[] renderers = GetComponentsInChildren<Renderer>();
			if (renderers.Length == 0) return 0f;
			Bounds b = renderers[0].bounds;
			foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
			return b.max.y - transform.position.y;
		}

		private void Build() {
			// unparented so a rolling or tilting object doesn't tilt its bars
			canvasObject = new GameObject(name + "_StatBars");
			Canvas canvas = canvasObject.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.WorldSpace;
			canvasObject.transform.localScale = Vector3.one * canvasScale;

			VerticalLayoutGroup layout = canvasObject.AddComponent<VerticalLayoutGroup>();
			layout.childAlignment = TextAnchor.LowerCenter;
			layout.spacing = 6f;
			layout.childControlHeight = false;
			layout.childControlWidth = false;
			ContentSizeFitter fitter = canvasObject.AddComponent<ContentSizeFitter>();
			fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			((RectTransform)canvasObject.transform).pivot = new Vector2(0.5f, 0f);

			foreach (InstanceStat stat in stats.statList) {
				if (onlyShow.Count > 0 && !onlyShow.Contains(stat.statName)) continue;
				rows.Add(BuildRow(stat));
			}
		}

		private Row BuildRow(InstanceStat stat) {
			GameObject rowObj = new GameObject(stat.statName, typeof(RectTransform));
			rowObj.transform.SetParent(canvasObject.transform, false);
			((RectTransform)rowObj.transform).sizeDelta = new Vector2(180f, 26f);

			Image back = new GameObject("Back", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
			back.transform.SetParent(rowObj.transform, false);
			back.color = new Color(0f, 0f, 0f, 0.6f);
			Stretch(back.rectTransform);

			Image fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
			fill.transform.SetParent(rowObj.transform, false);
			fill.color = ColorFor(stat.statName);
			Stretch(fill.rectTransform);

			TextMeshProUGUI label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
			label.transform.SetParent(rowObj.transform, false);
			label.fontSize = 18f;
			label.alignment = TextAlignmentOptions.Center;
			label.color = Color.white;
			Stretch(label.rectTransform);

			return new Row { stat = stat, fill = fill.rectTransform, label = label };
		}

		private static void Stretch(RectTransform rect) {
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
		}

		// same color for the same stat name everywhere
		private static Color ColorFor(string statName) {
			switch (statName) {
				case "Health": return new Color(0.85f, 0.2f, 0.2f);
				case "Durability": return new Color(0.75f, 0.55f, 0.3f);
				case "Yield": return new Color(0.45f, 0.8f, 0.3f);
				case "Regrowth": return new Color(0.3f, 0.65f, 0.4f);
				case "Ripeness": return new Color(0.95f, 0.65f, 0.2f);
				case "Fear": return new Color(0.6f, 0.4f, 0.85f);
				default:
					Random.State saved = Random.state;
					Random.InitState(statName.GetHashCode());
					Color c = Color.HSVToRGB(Random.value, 0.6f, 0.9f);
					Random.state = saved;
					return c;
			}
		}

		void LateUpdate() {
			if (canvasObject == null || stats == null) return;
			if (cam == null && Camera.main != null) cam = Camera.main.transform;
			if (cam == null) return;

			bool justChanged = Time.time - lastChange < showAfterChange
				&& (cam.position - transform.position).sqrMagnitude < changeShowDistance * changeShowDistance;
			bool show = Focus(cam) == this || justChanged;
			if (canvasObject.activeSelf != show) canvasObject.SetActive(show);
			if (!show) return;

			canvasObject.transform.position = transform.position + Vector3.up * topOffset;
			Vector3 look = canvasObject.transform.position - cam.position;
			look.y = 0f;
			if (look.sqrMagnitude > 0.0001f) canvasObject.transform.rotation = Quaternion.LookRotation(look);

			foreach (Row row in rows) {
				float t = row.stat.GetNormalized();
				row.fill.anchorMax = new Vector2(t, 1f);
				row.label.text = row.stat.statName + "  " + Mathf.CeilToInt(row.stat.value) + "/" + Mathf.CeilToInt(row.stat.max);
			}
		}
	}
}
