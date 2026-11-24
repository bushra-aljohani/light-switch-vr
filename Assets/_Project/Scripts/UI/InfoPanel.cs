using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LightSwitch
{
    /// <summary>
    /// Reusable world-space info panel (title + body + footer). Sized for reading at 1.5-2 m in VR:
    /// 1.2 m x 0.7 m, large TextMeshPro text, clickable with XR controllers.
    /// Layout: title on top, body fills the space right under it (text shrinks to fit instead of being cut),
    /// footer is a fixed row at the bottom. Use InfoPanel.Build(...) to create one, SetContent(...) to change the text.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class InfoPanel : MonoBehaviour
    {
        public const string DefaultFooter = "Simplified educational model";

        public const float CanvasWidth = 1200f;     // canvas units; scale 0.001 => metres
        public const float CanvasHeight = 700f;
        public const float WorldScale = 0.001f;
        public const float ComfortDistance = 1.75f; // inside the 1.5-2 m comfort range

        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] TMP_Text footerText;
        [SerializeField] RectTransform contentRoot;  // free area over the whole panel for extra items (buttons, images)
        [SerializeField] RectTransform column;       // the vertical layout holding title / body / footer

        public TMP_Text Title => titleText;
        public TMP_Text Body => bodyText;
        public TMP_Text Footer => footerText;
        public RectTransform ContentRoot => contentRoot;

        public void SetContent(string title, string body)
        {
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
        }

        /// <summary>
        /// Add a fixed-height row between the body and the footer (for buttons, a plot, an image).
        /// The body text gives up exactly that much space, so nothing overlaps.
        /// </summary>
        public RectTransform AddRow(float height, string rowName = "Row")
        {
            var row = new GameObject(rowName, typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
            row.SetParent(column, false);
            row.SetSiblingIndex(footerText.transform.GetSiblingIndex());
            var le = row.GetComponent<LayoutElement>();
            le.minHeight = height; le.preferredHeight = height; le.flexibleHeight = 0f;
            return row;
        }

        /// <summary>Set the text sizes (canvas units). Body text still shrinks to fit down to bodyMin. Bigger sizes = fewer words per panel.</summary>
        public void SetFontSizes(float titleMax, float bodyMax, float bodyMin, float footer = 24f)
        {
            if (titleText != null) { titleText.fontSizeMax = titleMax; titleText.fontSizeMin = Mathf.Min(titleText.fontSizeMin, titleMax); }
            if (bodyText != null) { bodyText.fontSizeMax = bodyMax; bodyText.fontSizeMin = Mathf.Min(bodyMin, bodyMax); }
            if (footerText != null) footerText.fontSize = footer;
        }

        public void SetFooter(string footer)
        {
            if (footerText != null) footerText.text = footer;
        }

        /// <summary>
        /// Place the panel in front of the head at a comfortable distance, turned to face the viewer
        /// (turns only around the vertical axis so text never tilts). Moves the panel, never the camera.
        /// </summary>
        public void PlaceInFront(Transform head, float distance = ComfortDistance, float heightOffset = 0f)
        {
            if (head == null) return;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 pos = head.position + forward * distance;
            pos.y = head.position.y + heightOffset;
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }

        /// <summary>Create a panel from code. Colours come from the shared Palette.</summary>
        public static InfoPanel Build(Palette palette, string objectName = "InfoPanel",
                                      string title = "Title", string body = "Body text")
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(CanvasWidth, CanvasHeight);
            rt.localScale = Vector3.one * WorldScale;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 3f;            // crisp text up close in a headset
            go.AddComponent<TrackedDeviceGraphicRaycaster>();   // lets XR controllers click buttons

            // Background, then a border drawn as four thin strips (a full-size image under the
            // translucent background would tint the whole panel with the border colour).
            var bg = NewImage(rt, "Background", palette.panelBackground);
            Stretch(bg.rectTransform, 0f);
            const float b = 6f;
            AddStrip(rt, "Border Top", palette.panelBorder, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, b));
            AddStrip(rt, "Border Bottom", palette.panelBorder, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, b));
            AddStrip(rt, "Border Left", palette.panelBorder, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(b, 0f));
            AddStrip(rt, "Border Right", palette.panelBorder, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(b, 0f));

            // Text column: title / body (fills) / footer (fixed)
            var column = new GameObject("Text Column", typeof(RectTransform)).GetComponent<RectTransform>();
            column.SetParent(rt, false);
            Stretch(column, 0f);
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(60, 60, 36, 26);
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var titleTmp = NewText(column, "Title", title, 60, FontStyles.Bold, palette.cyan);
            titleTmp.alignment = TextAlignmentOptions.TopLeft;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 36;
            titleTmp.fontSizeMax = 60;
            var titleLe = titleTmp.gameObject.AddComponent<LayoutElement>();
            titleLe.minHeight = 70;

            var bodyTmp = NewText(column, "Body", body, 38, FontStyles.Normal, palette.textPrimary);
            bodyTmp.alignment = TextAlignmentOptions.TopLeft;
            bodyTmp.enableAutoSizing = true;             // shrink to fit instead of being cut off
            bodyTmp.fontSizeMin = 26;
            bodyTmp.fontSizeMax = 38;
            var bodyLe = bodyTmp.gameObject.AddComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f;
            bodyLe.minHeight = 120;

            var footerTmp = NewText(column, "Footer", DefaultFooter, 26, FontStyles.Italic, palette.textMuted);
            footerTmp.alignment = TextAlignmentOptions.BottomRight;
            footerTmp.textWrappingMode = TextWrappingModes.NoWrap;
            footerTmp.overflowMode = TextOverflowModes.Overflow;
            var footerLe = footerTmp.gameObject.AddComponent<LayoutElement>();
            footerLe.minHeight = 40;
            footerLe.preferredHeight = 40;
            footerLe.flexibleHeight = 0f;

            // free area on top of everything for extra items
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(rt, false);
            Stretch(content, 0f);

            var panel = go.AddComponent<InfoPanel>();
            panel.titleText = titleTmp;
            panel.bodyText = bodyTmp;
            panel.footerText = footerTmp;
            panel.contentRoot = content;
            panel.column = column;
            return panel;
        }

        static void AddStrip(RectTransform parent, string name, Color color,
                             Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
        {
            var img = NewImage(parent, name, color);
            var r = img.rectTransform;
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
            r.pivot = pivot;
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = size;
        }

        static Image NewImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static TMP_Text NewText(RectTransform parent, string name, string text, float size, FontStyles style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAlignmentOptions.Left;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        static void Stretch(RectTransform r, float inset)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(inset, inset);
            r.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
