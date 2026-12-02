using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WarehouseHunt.UI
{
    /// <summary>Small helper to build uGUI from code (no prefab/font asset dependencies).</summary>
    public static class UIFactory
    {
        static Font _font;
        public static readonly Color Accent = new Color(0.98f, 0.72f, 0.12f);
        public static readonly Color Panel = new Color(0.04f, 0.045f, 0.05f, 0.88f);
        public static readonly Color TextColor = new Color(0.92f, 0.92f, 0.9f);

        public static Font Font
        {
            get
            {
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static Canvas CreateCanvas(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent) go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            Object.DontDestroyOnLoad(go);
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            return rt;
        }

        public static Image Image(string name, Transform parent, Color color)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Text(string name, Transform parent, string text, int size, TextAnchor anchor, Color? color = null, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color ?? TextColor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(string label, Transform parent, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = size.x; le.preferredHeight = size.y;
            var img = go.GetComponent<Image>();
            img.color = new Color(1, 1, 1, 0.06f);
            var b = go.GetComponent<Button>();
            var cols = b.colors;
            cols.normalColor = new Color(1, 1, 1, 1);
            cols.highlightedColor = new Color(1.0f, 0.78f, 0.3f, 1f);
            cols.pressedColor = new Color(0.9f, 0.6f, 0.1f, 1f);
            cols.selectedColor = new Color(1.0f, 0.78f, 0.3f, 1f);
            cols.colorMultiplier = 1.6f;
            b.colors = cols;
            b.onClick.AddListener(onClick);
            var t = Text("Label", go.transform, label.ToUpperInvariant(), 26, TextAnchor.MiddleLeft, TextColor, FontStyle.Bold);
            ((RectTransform)t.transform).offsetMin = new Vector2(24, 0);
            return b;
        }

        public static Slider Slider(string label, Transform parent, float min, float max, float value, UnityEngine.Events.UnityAction<float> onChange, string format = "0.00")
        {
            var row = new GameObject(label, typeof(RectTransform), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 52;
            row.GetComponent<LayoutElement>().preferredWidth = 520;
            var lbl = Text("Label", row.transform, label, 22, TextAnchor.MiddleLeft);
            ((RectTransform)lbl.transform).anchorMax = new Vector2(0.45f, 1);
            var valueText = Text("Value", row.transform, value.ToString(format), 22, TextAnchor.MiddleRight, Accent);
            ((RectTransform)valueText.transform).anchorMin = new Vector2(0.88f, 0);

            var sRt = Rect("Slider", row.transform, new Vector2(0.47f, 0.3f), new Vector2(0.85f, 0.7f), Vector2.zero, Vector2.zero);
            var bg = sRt.gameObject.AddComponent<Image>();
            bg.color = new Color(1, 1, 1, 0.12f);
            var slider = sRt.gameObject.AddComponent<Slider>();
            var fillArea = Rect("Fill Area", sRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fill = Image("Fill", fillArea, Accent);
            var handleArea = Rect("Handle Area", sRt, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
            var handle = Image("Handle", handleArea, Color.white);
            ((RectTransform)handle.transform).sizeDelta = new Vector2(16, 0);
            ((RectTransform)handle.transform).anchorMin = new Vector2(0, -0.6f);
            ((RectTransform)handle.transform).anchorMax = new Vector2(0, 1.6f);
            slider.fillRect = (RectTransform)fill.transform;
            slider.handleRect = (RectTransform)handle.transform;
            slider.targetGraphic = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            slider.onValueChanged.AddListener(v => { valueText.text = v.ToString(format); onChange(v); });
            return slider;
        }

        public static Toggle Toggle(string label, Transform parent, bool value, UnityEngine.Events.UnityAction<bool> onChange)
        {
            var row = new GameObject(label, typeof(RectTransform), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 48;
            row.GetComponent<LayoutElement>().preferredWidth = 520;
            var lbl = Text("Label", row.transform, label, 22, TextAnchor.MiddleLeft);
            ((RectTransform)lbl.transform).anchorMax = new Vector2(0.8f, 1);
            var boxRt = Rect("Box", row.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-34, -14), new Vector2(-6, 14));
            var box = boxRt.gameObject.AddComponent<Image>();
            box.color = new Color(1, 1, 1, 0.15f);
            var check = Image("Check", boxRt, Accent);
            ((RectTransform)check.transform).offsetMin = new Vector2(5, 5);
            ((RectTransform)check.transform).offsetMax = new Vector2(-5, -5);
            var t = row.AddComponent<Toggle>();
            t.targetGraphic = box;
            t.graphic = check;
            t.isOn = value;
            t.onValueChanged.AddListener(onChange);
            return t;
        }
    }
}
