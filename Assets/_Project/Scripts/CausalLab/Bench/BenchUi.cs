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
        // One palette for all bench UI (D-089): white panels, dark navy text, one blue accent, amber only for silencing.
        public static readonly Color Ink = new Color(0.06f, 0.10f, 0.21f);
        public static readonly Color InkMuted = new Color(0.36f, 0.43f, 0.54f);
        public static readonly Color Paper = Color.white;
        public static readonly Color Line = new Color(0.86f, 0.89f, 0.93f);
        public static readonly Color Tint = new Color(0.94f, 0.96f, 0.99f);      // very light blue-grey for tiles
        public static readonly Color ButtonBlue = new Color(0.10f, 0.42f, 0.86f);
        public static readonly Color ButtonChosen = new Color(0.05f, 0.27f, 0.60f);
        public static readonly Color Warn = new Color(0.80f, 0.46f, 0f);
        public static readonly Color ShadowColor = new Color(0.02f, 0.06f, 0.18f, 0.30f);

        // Inter (OFL), three weights, made by Tools > Light Switch > Build > Bench Style Assets. Missing assets fall back to the default font.
        static TMP_FontAsset fRegular, fSemi, fBold;
        public static TMP_FontAsset FontRegular => fRegular ? fRegular : fRegular = Resources.Load<TMP_FontAsset>("BenchStyle/Inter Regular SDF");
        public static TMP_FontAsset FontSemiBold => fSemi ? fSemi : fSemi = Resources.Load<TMP_FontAsset>("BenchStyle/Inter SemiBold SDF");
        public static TMP_FontAsset FontBold => fBold ? fBold : fBold = Resources.Load<TMP_FontAsset>("BenchStyle/Inter Bold SDF");

        /// <summary>Gives a text the Inter weight that matches its style (bold style becomes the Bold font asset, no fake bold).</summary>
        public static void ApplyFont(TMP_Text t, bool semi = false)
        {
            if (t == null) return;
            bool bold = (t.fontStyle & FontStyles.Bold) != 0;
            var f = bold ? FontBold : (semi ? FontSemiBold : FontRegular);
            if (f == null) return;
            t.font = f;
            if (bold) t.fontStyle &= ~FontStyles.Bold;
        }

        /// <summary>A card: soft shadow plus a rounded panel of the given colour.</summary>
        public static Image Card(RectTransform parent, string name, Color color, float x, float y, float w, float h, float shadow = 14f)
        {
            if (shadow > 0f)
            {
                var sh = Panel(parent, name + " shadow", ShadowColor, x - shadow, y - shadow * 0.4f, w + shadow * 2f, h + shadow * 2f);
                sh.sprite = BenchIcons.Shadow; sh.type = Image.Type.Sliced;
            }
            return Panel(parent, name, color, x, y, w, h);
        }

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
            // A plain raycaster too: the XR Interaction Simulator (point and click) finds buttons through it and then presses the trigger, and a desktop mouse can click them
            canvas.worldCamera = Camera.main;
            go.AddComponent<GraphicRaycaster>();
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
            ApplyFont(t);
            t.textWrappingMode = TextWrappingModes.Normal; t.raycastTarget = false;
            if (autoSize) { t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * 0.5f; }
            Place((RectTransform)go.transform, x, y, w, h);
            return t;
        }

        public static Button Button(RectTransform parent, string name, string label, float fontSize, float x, float y, float w, float h, UnityAction onClick, Sprite icon = null)
        {
            var go = new GameObject("Button " + name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = BenchIcons.Rounded; img.type = Image.Type.Sliced; img.color = ButtonBlue;
            go.AddComponent<BenchButtonFx>();
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var c = btn.colors;
            c.normalColor = Color.white; c.highlightedColor = new Color(0.82f, 0.92f, 1f); c.pressedColor = new Color(0.65f, 0.78f, 0.95f);
            c.selectedColor = Color.white; c.disabledColor = new Color(0.72f, 0.75f, 0.78f, 0.75f);
            btn.colors = c;
            if (onClick != null) btn.onClick.AddListener(onClick);
            Place((RectTransform)go.transform, x, y, w, h);
            float pad = 14f, iconSize = Mathf.Min(h * 0.5f, fontSize * 1.15f);
            if (icon != null) pad = 14f + iconSize + 8f;
            var t = Text((RectTransform)go.transform, "Label", label, fontSize, Color.white, pad, 4f, w - pad - 14f, h - 8f,
                         TextAlignmentOptions.Center, FontStyles.Normal, true);
            ApplyFont(t, true);
            if (icon != null)
            {
                var ic = Icon((RectTransform)go.transform, "Icon", icon, 18f, (h - iconSize) * 0.5f, iconSize);
                ic.color = Color.white;
            }
            return btn;
        }

        public static void SetLabel(Button b, string text) { var t = b.GetComponentInChildren<TMP_Text>(); if (t != null) t.text = text; }
        public static void SetColor(Button b, Color c) { b.GetComponent<Image>().color = c; }
    }
}
