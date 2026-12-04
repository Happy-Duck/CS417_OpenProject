using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Shared;

namespace Alyssa
{
    public class ResourceCounter : MonoBehaviour
    {
        [System.Serializable]
        public class Line
        {
            public string label;
            public Resource resource;
            [Tooltip("Value turns the warning color at or below this amount (0 = never)")]
            public float lowAt;
        }

        public string title = "Stock";
        public Line[] lines;
        public float characterSize = 0.008f;
        public TutorialPanel.PanelStyle style = new TutorialPanel.PanelStyle();
        public Color lowColor = new Color(1f, 0.45f, 0.25f, 1f);

        // Same text setup as TutorialPanel so the sizes match
        const int FontSize = 96;
        const float FontScale = 64f / FontSize;

        class Shape
        {
            public Transform t;
            public Mesh mesh;
            public Material mat;
            float w = -1f, h = -1f;

            public void Set(float width, float height, float radius)
            {
                if (Mathf.Abs(width - w) < 0.0001f && Mathf.Abs(height - h) < 0.0001f) return;
                w = width; h = height;
                BuildRounded(mesh, width, height, radius);
            }
        }

        Shape shadow, border, bg;
        TextMesh titleText, labelText, valueText;
        readonly StringBuilder labels = new StringBuilder();
        readonly StringBuilder values = new StringBuilder();
        string lastLabels, lastValues;
        float cs;

        void Awake()
        {
            cs = characterSize * FontScale;

            shadow = MakeShape("Shadow", new Color(0f, 0f, 0f, 0.35f), -1);
            border = MakeShape("Border", style.accent, 0);
            bg = MakeShape("Background", style.background, 1);

            titleText = MakeText("Title", cs * 1.25f, style.accent, TextAnchor.UpperLeft, FontStyle.Bold, 2);
            labelText = MakeText("Labels", cs, style.textColor, TextAnchor.UpperLeft, FontStyle.Normal, 2);
            valueText = MakeText("Values", cs, style.accent, TextAnchor.UpperRight, FontStyle.Bold, 2);
            titleText.text = title;
        }

        void Update()
        {
            labels.Length = 0;
            values.Length = 0;

            foreach (Line l in lines)
            {
                if (l.resource == null) continue;

                float v = l.resource.Value;
                bool low = l.lowAt > 0f && v <= l.lowAt;
                string hex = ColorUtility.ToHtmlStringRGB(low ? lowColor : style.accent);

                if (labels.Length > 0) { labels.Append('\n'); values.Append('\n'); }
                labels.Append(l.label);
                values.Append("<color=#").Append(hex).Append('>').Append(Mathf.RoundToInt(v)).Append("</color>");
            }

            string ls = labels.ToString();
            string vs = values.ToString();
            if (ls != lastLabels) { lastLabels = ls; labelText.text = ls; }
            if (vs != lastValues) { lastValues = vs; valueText.text = vs; }
        }

        void LateUpdate()
        {
            float em = cs * FontSize * 0.1f;
            float pad = em * 0.6f;
            float gap = em * 0.45f;

            Vector2 ts = Size(titleText);
            Vector2 lsz = Size(labelText);
            Vector2 vsz = Size(valueText);

            float rowsH = Mathf.Max(lsz.y, vsz.y);
            float contentW = Mathf.Max(ts.x, lsz.x + gap * 3f + vsz.x);

            float w = Mathf.Max(contentW, em * 8f) + pad * 2f;
            float h = pad * 2f + ts.y + gap + rowsH;

            float radius = em * 0.6f;
            float bw = em * 0.1f;

            bg.Set(w, h, radius);
            bg.t.localPosition = new Vector3(0f, 0f, 0.001f);
            border.Set(w + bw * 2f, h + bw * 2f, radius + bw);
            border.t.localPosition = new Vector3(0f, 0f, 0.002f);
            shadow.Set(w + bw * 2f, h + bw * 2f, radius + bw);
            shadow.t.localPosition = new Vector3(em * 0.12f, -em * 0.12f, 0.003f);

            float left = -w * 0.5f + pad;
            float y = h * 0.5f - pad;

            titleText.transform.localPosition = new Vector3(left, y, -0.001f);
            y -= ts.y + gap;
            labelText.transform.localPosition = new Vector3(left, y, -0.001f);
            valueText.transform.localPosition = new Vector3(w * 0.5f - pad, y, -0.001f);
        }

        // ---------- building (same approach as TutorialPanel) ----------

        Shape MakeShape(string n, Color c, int order)
        {
            GameObject g = new GameObject(n);
            g.transform.SetParent(transform, false);

            Shape s = new Shape();
            s.t = g.transform;
            s.mesh = new Mesh();
            s.mesh.name = n;
            g.AddComponent<MeshFilter>().sharedMesh = s.mesh;

            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("UI/Default");
            s.mat = new Material(sh);
            s.mat.color = c;

            MeshRenderer mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = s.mat;
            mr.sortingOrder = order;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return s;
        }

        static Font cachedFont;
        static Font GetFont()
        {
            if (cachedFont != null) return cachedFont;
            cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (cachedFont == null) cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 64);
            return cachedFont;
        }

        TextMesh MakeText(string n, float size, Color c, TextAnchor anchor, FontStyle fs, int order)
        {
            GameObject g = new GameObject(n);
            g.transform.SetParent(transform, false);

            TextMesh tm = g.AddComponent<TextMesh>();
            tm.font = GetFont();
            tm.fontSize = FontSize;
            tm.fontStyle = fs;
            tm.characterSize = size;
            tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.UpperRight ? TextAlignment.Right : TextAlignment.Left;
            tm.richText = true;
            tm.color = c;

            MeshRenderer mr = g.GetComponent<MeshRenderer>();
            mr.sharedMaterial = tm.font.material;
            mr.sortingOrder = order;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return tm;
        }

        static Vector2 Size(TextMesh tm)
        {
            if (tm == null || string.IsNullOrEmpty(tm.text)) return Vector2.zero;
            Bounds b = tm.GetComponent<MeshRenderer>().localBounds;
            return new Vector2(b.size.x, b.size.y);
        }

        static void BuildRounded(Mesh m, float w, float h, float r)
        {
            const int seg = 6;
            r = Mathf.Max(0.0001f, Mathf.Min(r, Mathf.Min(w, h) * 0.5f));

            int n = (seg + 1) * 4;
            Vector3[] v = new Vector3[n + 1];
            Color32[] col = new Color32[n + 1];
            int[] tri = new int[n * 3];

            Vector2[] centers =
            {
                new Vector2(w * 0.5f - r, h * 0.5f - r),
                new Vector2(-w * 0.5f + r, h * 0.5f - r),
                new Vector2(-w * 0.5f + r, -h * 0.5f + r),
                new Vector2(w * 0.5f - r, -h * 0.5f + r)
            };

            int k = 0;
            for (int c = 0; c < 4; c++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = (c * 90f + i * 90f / seg) * Mathf.Deg2Rad;
                    v[k++] = new Vector3(centers[c].x + Mathf.Cos(a) * r, centers[c].y + Mathf.Sin(a) * r, 0f);
                }

            v[n] = Vector3.zero;
            for (int i = 0; i <= n; i++) col[i] = new Color32(255, 255, 255, 255);

            for (int i = 0; i < n; i++)
            {
                tri[i * 3] = n;
                tri[i * 3 + 1] = (i + 1) % n;
                tri[i * 3 + 2] = i;
            }

            m.Clear();
            m.vertices = v;
            m.colors32 = col;
            m.triangles = tri;
            m.RecalculateBounds();
        }

        void OnDestroy()
        {
            foreach (Shape s in new[] { shadow, border, bg })
            {
                if (s == null) continue;
                if (s.mesh != null) Destroy(s.mesh);
                if (s.mat != null) Destroy(s.mat);
            }
        }
    }
}