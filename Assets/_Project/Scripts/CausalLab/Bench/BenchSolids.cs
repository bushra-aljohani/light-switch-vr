using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace LightSwitch
{
    /// <summary>
    /// The solid volumes of the lab (the bench from the floor up to its top, the two glass chambers, the room walls, floor and ceiling).
    /// Hands (the simulated controllers on the desktop) are kept out of them, so they stop at surfaces instead of going under the table.
    /// </summary>
    public static class BenchSolids
    {
        static readonly List<Bounds> boxes = new List<Bounds>();
        static Bounds room; static bool hasRoom;

        public static void Clear() { boxes.Clear(); hasRoom = false; }
        public static void AddBox(Bounds b) { boxes.Add(b); }
        public static void SetRoom(Bounds inner) { room = inner; hasRoom = true; }

        /// <summary>The bench is solid from the floor up to the top of its worktop collider.</summary>
        public static void AddBench(Collider top)
        {
            if (top == null) return;
            var b = top.bounds;
            boxes.Add(new Bounds(new Vector3(b.center.x, b.max.y * 0.5f, b.center.z), new Vector3(b.size.x, b.max.y, b.size.z)));
        }

        public static void AddCollider(Collider c) { if (c != null) boxes.Add(c.bounds); }

        public static bool Inside(Vector3 p, float radius)
        {
            foreach (var bx in boxes) { var b = bx; b.Expand(radius * 2f); if (b.Contains(p)) return true; }
            return false;
        }

        /// <summary>Returns the nearest point to p that is at least "radius" away from every solid and inside the room.</summary>
        public static Vector3 PushOut(Vector3 p, float radius)
        {
            if (hasRoom)
                p = new Vector3(Mathf.Clamp(p.x, room.min.x + radius, room.max.x - radius),
                                Mathf.Clamp(p.y, room.min.y + radius, room.max.y - radius),
                                Mathf.Clamp(p.z, room.min.z + radius, room.max.z - radius));
            for (int pass = 0; pass < 3; pass++)
            {
                bool moved = false;
                foreach (var bx in boxes)
                {
                    var b = bx; b.Expand(radius * 2f);
                    if (!b.Contains(p)) continue;
                    float[] d = { p.x - b.min.x, b.max.x - p.x, p.y - b.min.y, b.max.y - p.y, p.z - b.min.z, b.max.z - p.z };
                    Vector3[] dir = { Vector3.left, Vector3.right, Vector3.down, Vector3.up, Vector3.back, Vector3.forward };
                    int best = 0; float bestCost = float.MaxValue;
                    for (int k = 0; k < 6; k++)
                    {
                        float cost = d[k] * (k == 3 ? 0.7f : k == 2 ? 4f : 1f);      // up is preferred, down is almost never chosen
                        if (cost < bestCost) { bestCost = cost; best = k; }
                    }
                    p += dir[best] * (d[best] + 0.002f);
                    moved = true;
                }
                if (!moved) break;
            }
            return p;
        }
    }

    /// <summary>
    /// Desktop only: keeps a simulated controller (a hand) out of the bench, the chambers and the walls. The tracked pose is set every frame by the
    /// simulator, so this only moves the hand for as long as it is inside something. In a headset it does nothing (a real hand cannot be stopped).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class BenchHandGuard : MonoBehaviour
    {
        public float radius = 0.06f;

        void OnEnable() { Application.onBeforeRender += Clamp; }
        void OnDisable() { Application.onBeforeRender -= Clamp; }
        void Update() { Clamp(); }
        void LateUpdate() { Clamp(); }

        void Clamp()
        {
            if (UnityEngine.XR.XRSettings.isDeviceActive) return;
            var p = transform.position;
            var q = BenchSolids.PushOut(p, radius);
            if ((q - p).sqrMagnitude > 1e-8f) transform.position = q;
        }
    }

    /// <summary>
    /// Runs after the normal grab transformer and pushes the held object out of the bench, the chambers and the walls, so a card held by a hand
    /// or a ray stops at the table surface instead of going into it.
    /// </summary>
    public class BenchSolidTransformer : XRBaseGrabTransformer
    {
        public float radius = 0.045f;
        public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
        {
            targetPose.position = BenchSolids.PushOut(targetPose.position, radius);
        }
    }

    /// <summary>
    /// Desktop only: the wand is held like a tool in the hand (a little to the right, below and ahead of the hand, pointing along the ray), not at the far
    /// end of the ray where a far grab would leave it. So the beam always goes where the ray aims, and the wand is small in the picture. In a headset the
    /// wand stays exactly in the hand.
    /// </summary>
    public class BenchWandTransformer : XRBaseGrabTransformer
    {
        public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
        {
            if (UnityEngine.XR.XRSettings.isDeviceActive || grabInteractable.interactorsSelecting.Count == 0) return;
            var c = grabInteractable.interactorsSelecting[0] as Component;
            if (c == null || c is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor) return;
            var t = c.transform;
            targetPose.position = t.position + t.right * 0.13f + t.up * 0.04f + t.forward * 0.22f;
            // the wand turns in a little so its beam meets the ray where the ray ends (the wand is held beside the ray, not on it)
            float dist = Physics.Raycast(t.position, t.forward, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore) ? Mathf.Max(0.5f, hit.distance) : 1.2f;
            Vector3 aim = t.position + t.forward * dist;
            targetPose.rotation = Quaternion.LookRotation((aim - targetPose.position).normalized, t.up);
        }
    }
}
