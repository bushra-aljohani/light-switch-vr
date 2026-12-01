using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// Keeps the light wand out of the glass chambers. A few points along the wand (handle to tip) are tested against the chamber boxes; if one is inside,
    /// the whole wand is pushed out by the shortest way. It is applied after the grab has placed the wand (late and just before rendering), so a held
    /// wand can never poke through the glass. When the wand is not held for a moment it goes back to its holder.
    /// </summary>
    public class BenchWandGuard : MonoBehaviour
    {
        public BoxCollider[] chambers;
        public Collider benchTop;                 // the bench is solid from the floor up to its top surface
        public Transform handle, tip;
        public Vector3 restPosition; public Quaternion restRotation;
        public UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grab;
        const float Margin = 0.02f, ChamberMargin = 0.07f;
        float freeSince = -1f;

        void OnEnable() { Application.onBeforeRender += Clamp; }
        void OnDisable() { Application.onBeforeRender -= Clamp; }
        void LateUpdate() { Clamp(); ReturnToHolder(); }

        void Clamp()
        {
            if (chambers == null || handle == null || tip == null || (grab != null && !grab.isSelected)) return;
            for (int pass = 0; pass < 3; pass++)
            {
                bool moved = false;
                if (benchTop != null)
                {
                    var bb = benchTop.bounds; var solid = new Bounds(new Vector3(bb.center.x, bb.max.y * 0.5f, bb.center.z), new Vector3(bb.size.x, bb.max.y, bb.size.z));
                    for (int i = 0; i <= 6; i++)
                    {
                        Vector3 p = Vector3.Lerp(handle.position, tip.position, i / 6f);
                        if (solid.Contains(p)) { transform.position += Vector3.up * (solid.max.y - p.y + Margin); moved = true; break; }
                    }
                }
                foreach (var c in chambers)
                {
                    if (c == null) continue;
                    var b = c.bounds; b.Expand(ChamberMargin * 2f);
                    for (int i = 0; i <= 6; i++)
                    {
                        Vector3 p = Vector3.Lerp(handle.position, tip.position, i / 6f);
                        if (!b.Contains(p)) continue;
                        // shortest way out of the box (up is preferred when it is about as short)
                        Vector3 push = Vector3.zero; float best = float.MaxValue;
                        float[] d = { p.x - b.min.x, b.max.x - p.x, p.y - b.min.y, b.max.y - p.y, p.z - b.min.z, b.max.z - p.z };
                        Vector3[] dir = { Vector3.left, Vector3.right, Vector3.down, Vector3.up, Vector3.back, Vector3.forward };
                        for (int k = 0; k < 6; k++)
                        {
                            float cost = d[k] * (k == 3 ? 0.8f : k == 2 ? 3f : 1f);
                            if (cost < best) { best = cost; push = dir[k] * (d[k] + 0.002f); }
                        }
                        transform.position += push; moved = true; break;
                    }
                }
                if (!moved) break;
            }
        }

        void ReturnToHolder()
        {
            if (grab == null) return;
            if (grab.isSelected) { freeSince = -1f; return; }
            if (freeSince < 0f) freeSince = Time.time;
            if (Time.time - freeSince < 0.8f) return;
            if ((transform.position - restPosition).sqrMagnitude < 0.0004f) return;
            var rb = GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            transform.SetPositionAndRotation(restPosition, restRotation);
        }
    }
}
