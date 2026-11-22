using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace LightSwitch
{
    /// <summary>Small helpers to build world-space panel UI from code (buttons that XR controllers can click).</summary>
    public static class UiKit
    {
        public static Button Button(RectTransform parent, string text, Palette pal, UnityAction onClick, float maxFont = 34f)
        {
            var go = new GameObject("Button " + text, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.08f, 0.2f, 0.32f, 1f);
            var btn = go.GetComponent<Button>();
            var c = btn.colors;
            c.highlightedColor = new Color(0.5f, 0.9f, 1f); c.pressedColor = new Color(0.3f, 0.6f, 0.9f);
            c.disabledColor = new Color(0.25f, 0.3f, 0.35f, 0.7f);
            btn.colors = c;
            if (onClick != null) btn.onClick.AddListener(onClick);

            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(go.transform, false);
            var lrt = (RectTransform)label.transform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(8, 4); lrt.offsetMax = new Vector2(-8, -4);
            var t = label.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontStyle = FontStyles.Bold; t.alignment = TextAlignmentOptions.Center; t.color = pal.textPrimary;
            t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = maxFont;
            t.raycastTarget = false;
            return btn;
        }

        public static void SetText(Button b, string text)
        {
            var t = b.GetComponentInChildren<TMP_Text>();
            if (t != null) t.text = text;
        }

        public static HorizontalLayoutGroup HorizontalRow(RectTransform row, float spacing = 14f)
        {
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            return h;
        }

        public static GridLayoutGroup Grid(RectTransform row, int columns, Vector2 cell, float spacing = 12f)
        {
            var g = row.gameObject.AddComponent<GridLayoutGroup>();
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = columns;
            g.cellSize = cell; g.spacing = new Vector2(spacing, spacing);
            return g;
        }
    }
}
