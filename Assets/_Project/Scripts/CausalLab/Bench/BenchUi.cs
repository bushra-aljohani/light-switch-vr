using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LightSwitch
{
    /// <summary>World-space UI helpers for the lab bench (light panels, dark text, rounded buttons). Layout uses canvas units with the origin at the top left.</summary>
    public static class BenchUi
    {
        public static readonly Color Ink = new Color(0.11f, 0.14f, 0.2f);
        public static readonly Color InkMuted = new Color(0.45f, 0.5f, 0.57f);
        public static readonly Color Paper = new Color(0.98f, 0.99f, 1f);
        public static readonly Color ButtonBlue = new Color(0.17f, 0.5f, 0.76f);
        public static readonly Color ButtonChosen = new Color(0.05f, 0.33f, 0.5f);
        public static readonly Color Warn = new Color(0.72f, 0.4f, 0f);

        /// <summary>A world-space canvas on this object. Size in canvas units; scale 0.001 = 1 unit per millimetre.</summary>
        public static RectTransform World(GameObject go, float width, float height, float scale)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height);
            rt.localScale = Vector3.one * scale;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            go.AddComponent<TrackedDeviceGraphicRaycaster>();      // lets rays and fingertips use the buttons
            return rt;
        }

        public static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        public static Image Panel(RectTransform parent, string name, Color color, float x, float y, float w, float h, bool rounded = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color; img.raycastTarget = false;
            if (rounded) { img.sprite = BenchIcons.Rounded; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; }
            Place((RectTransform)go.transform, x, y, w, h);
            return img;
        }

        public static Image Icon(RectTransform parent, string name, Sprite sprite, float x, float y, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.raycastTarget = false; img.preserveAspect = true;
            Place((RectTransform)go.transform, x, y, size, size);
            return img;
        }

        public static TMP_Text Text(RectTransform parent, string name, string text, float size, Color color, float x, float y, float w, float h,
                                    TextAlignmentOptions align = TextAlignmentOptions.TopLeft, FontStyles style = FontStyles.Normal, bool autoSize = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.fontStyle = style;
            t.textWrappingMode = TextWrappingModes.Normal; t.raycastTarget = false;
            if (autoSize) { t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * 0.5f; }
            Place((RectTransform)go.transform, x, y, w, h);
            return t;
        }

        public static Button Button(RectTransform parent, string name, string label, float fontSize, float x, float y, float w, float h, UnityAction onClick)
        {
            var go = new GameObject("Button " + name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = BenchIcons.Rounded; img.type = Image.Type.Sliced; img.color = ButtonBlue;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var c = btn.colors;
            c.normalColor = Color.white; c.highlightedColor = new Color(0.82f, 0.92f, 1f); c.pressedColor = new Color(0.65f, 0.78f, 0.95f);
            c.selectedColor = Color.white; c.disabledColor = new Color(0.72f, 0.75f, 0.78f, 0.75f);
            btn.colors = c;
            if (onClick != null) btn.onClick.AddListener(onClick);
            Place((RectTransform)go.transform, x, y, w, h);
            var t = Text((RectTransform)go.transform, "Label", label, fontSize, Color.white, 10f, 4f, w - 20f, h - 8f,
                         TextAlignmentOptions.Center, FontStyles.Bold, true);
            return btn;
        }

        public static void SetLabel(Button b, string text) { var t = b.GetComponentInChildren<TMP_Text>(); if (t != null) t.text = text; }
        public static void SetColor(Button b, Color c) { b.GetComponent<Image>().color = c; }
    }
}
