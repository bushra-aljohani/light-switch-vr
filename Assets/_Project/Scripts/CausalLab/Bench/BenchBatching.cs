using System.Collections.Generic;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// Draw-call saver: boxes that never move and share a material (the room walls, the bench, the 12 frame edges of a chamber) are merged into
    /// one mesh per material when the scene starts. The original renderers are only switched off (their colliders stay), so nothing changes visually.
    /// </summary>
    public static class BenchBatching
    {
        /// <summary>Merges the renderers by material into new objects under parent. Returns the new renderers.</summary>
        public static List<Renderer> Merge(Transform parent, IList<Renderer> items, string name)
        {
            var result = new List<Renderer>();
            var groups = new Dictionary<Material, List<Renderer>>();
            foreach (var r in items)
            {
                if (r == null || !r.enabled || r.GetComponent<MeshFilter>() == null || r.sharedMaterial == null) continue;
                if (!groups.TryGetValue(r.sharedMaterial, out var list)) groups[r.sharedMaterial] = list = new List<Renderer>();
                list.Add(r);
            }
            foreach (var kv in groups)
            {
                var list = kv.Value;
                var combine = new CombineInstance[list.Count];
                for (int i = 0; i < list.Count; i++)
                {
                    combine[i].mesh = list[i].GetComponent<MeshFilter>().sharedMesh;
                    combine[i].transform = parent.worldToLocalMatrix * list[i].transform.localToWorldMatrix;
                }
                var mesh = new Mesh { name = name + " merged" };
                mesh.CombineMeshes(combine, true, true);
                var go = new GameObject(name + " (" + kv.Key.name + ")");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kv.Key;
                mr.shadowCastingMode = list[0].shadowCastingMode; mr.receiveShadows = list[0].receiveShadows;
                foreach (var r in list) r.enabled = false;
                result.Add(mr);
            }
            return result;
        }

        /// <summary>Merges the static parts of the room and the bench (found by name under the root) and the frame edges of both chambers.</summary>
        public static void MergeScene(Transform labRoot, BenchChamber[] chambers)
        {
            if (labRoot != null)
            {
                var names = new HashSet<string> { "Back wall", "Back wall band", "Left wall", "Right wall", "Front wall", "Ceiling", "Bench top", "Bench body" };
                var items = new List<Renderer>();
                foreach (var r in labRoot.GetComponentsInChildren<MeshRenderer>(false)) if (names.Contains(r.name)) items.Add(r);
                Merge(labRoot, items, "Room and bench");
            }
            foreach (var c in chambers)
            {
                if (c == null || c.rim == null || c.rim.Length == 0) continue;
                var merged = Merge(c.transform, c.rim, "Frame");
                if (merged.Count > 0) c.rim = merged.ToArray();
            }
        }
    }
}
