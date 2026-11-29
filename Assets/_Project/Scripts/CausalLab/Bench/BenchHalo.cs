using UnityEngine;

namespace LightSwitch
{
    /// <summary>A soft ring around a circuit group while it is lit by blue light (the lit group is bright blue; the ring makes it easy to see).</summary>
    public class BenchHalo : MonoBehaviour
    {
        GroupNode node;
        SpriteRenderer ring;

        void Awake()
        {
            node = GetComponent<GroupNode>();
            var go = new GameObject("Halo");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            go.transform.localScale = Vector3.one * 0.78f;
            ring = go.AddComponent<SpriteRenderer>();
            ring.sprite = BenchIcons.Ring; ring.color = new Color(0.25f, 0.55f, 1f, 0f);
        }

        void Update()
        {
            Color g = node.GlowColorNow;
            bool blue = g.b > g.g * 1.4f;                       // blue light, not the cyan of a travelling signal
            float a = blue ? Mathf.Clamp01(node.GlowAmount * 1.4f) : 0f;
            var c = ring.color; c.a = Mathf.MoveTowards(c.a, a, Time.deltaTime * 4f); ring.color = c;
        }
    }
}
