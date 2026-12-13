using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightSwitch
{
    /// <summary>
    /// One cell group in the circuit: a small cluster of low-poly cells with a letter on it.
    /// Point at it and press select (grip/trigger/click) to choose it. It glows only when something happens to it.
    /// </summary>
    public class GroupNode : MonoBehaviour, ILightTarget
    {
        static readonly int ActiveId = Shader.PropertyToID("_Active");
        static readonly int ActiveColorId = Shader.PropertyToID("_ActiveColor");

        public string Id { get; private set; }
        public event Action<GroupNode> Clicked;
        /// <summary>Raised when the light wand's beam starts to hit this group (aim the wand = choose and fire).</summary>
        public event Action<GroupNode> BeamHit;
        public void SetIlluminated(bool lit) { if (lit) BeamHit?.Invoke(this); }

        Renderer[] renderers;
        TMP_Text letter;
        MaterialPropertyBlock block;
        Color glowColor = Color.cyan;
        float glow, glowTarget;
        bool hovered, selected;
        public bool PointerHovered {get;set;}

        public void Init(string id, Renderer[] cells, TMP_Text label)
        {
            Id = id; renderers = cells; letter = label;
            block = new MaterialPropertyBlock();
            var interactable = gameObject.AddComponent<XRSimpleInteractable>();
            interactable.hoverEntered.AddListener(_ => { hovered = true; });
            interactable.hoverExited.AddListener(_ => { hovered = false; });
            interactable.selectEntered.AddListener(_ => Clicked?.Invoke(this));
        }

        /// <summary>Read-only glow state (the bench halo reads it).</summary>
        public float GlowAmount => glow;
        public Color GlowColorNow => glowColor;
        public bool IsSelected => selected;

        public void SetLetter(string l) { if (letter != null) letter.text = l; }
        public void SetSelected(bool value) => selected = value;

        /// <summary>Glow in a colour (blue = light you shone, cyan = a signal reached it); fades out on its own.</summary>
        public void Glow(Color color, float amount = 1f)
        {
            glowColor = color; glowTarget = amount; glow = Mathf.Max(glow, 0.001f);
        }

        public void FadeOut() => glowTarget = 0f;

        void Update()
        {
            glow = Mathf.MoveTowards(glow, glowTarget, Time.deltaTime * (glowTarget > glow ? 6f : 1.5f));
            float shown = Mathf.Max(glow, selected ? 0.28f : 0f, hovered || PointerHovered ? 0.18f : 0f);
            Color c = selected && glow < 0.28f ? new Color(0.75f, 0.95f, 1f) * 1.6f : glowColor;
            foreach (var r in renderers)
            {
                r.GetPropertyBlock(block);
                block.SetFloat(ActiveId, shown);
                block.SetColor(ActiveColorId, c);
                r.SetPropertyBlock(block);
            }
            float s = 1f + (selected ? 0.08f : 0f) + (hovered ? 0.05f : 0f);
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * s, Time.deltaTime * 10f);
        }
    }
}
