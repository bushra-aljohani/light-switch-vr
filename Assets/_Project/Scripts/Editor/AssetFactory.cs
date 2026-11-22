using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightSwitch.EditorTools
{
    /// <summary>
    /// Tools > Light Switch > Build > Materials and Prefabs
    /// Rebuilds every material, generated mesh and reusable prefab of the shared look. Safe to run again.
    /// Look rules: dark bodies, fresnel rim so shapes read as 3D, translucent membranes, and light only on
    /// things that are active (spikes, lit cells, the wand beam). Blue is reserved for active light.
    /// </summary>
    public static class AssetFactory
    {
        const string Mats = "Assets/_Project/Art/Materials/";
        const string Models = "Assets/_Project/Art/Models/";
        const string Prefabs = "Assets/_Project/Prefabs/";

        static Palette pal;
        static Shader organic;

        [MenuItem("Tools/Light Switch/Build/Materials and Prefabs")]
        public static void BuildAll()
        {
            pal = AssetDatabase.LoadAssetAtPath<Palette>("Assets/_Project/Data/Palette.asset");
            organic = Shader.Find("LightSwitch/Organic");
            if (pal == null || organic == null) { Debug.LogError("[Light Switch] Palette or Organic shader missing."); return; }

            BuildMaterials();
            BuildMeshes();
            BuildModelPrefabs();
            BuildInfoPanelPrefab();
            BuildRigVariantLook();
            BuildWandAndDialPrefabs();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Light Switch] Materials and prefabs rebuilt.");
        }

        // ---------------------------------------------------------------- materials
        static Material Mat(string name, System.Action<Material> setup, Shader shader = null)
        {
            string path = Mats + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader != null ? shader : organic); AssetDatabase.CreateAsset(m, path); }
            else if (shader != null) m.shader = shader; else m.shader = organic;
            m.enableInstancing = true;
            setup(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Translucent(Material m, bool additive = false, bool cullOff = false)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", cullOff ? 0f : 2f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
        }

        static Color Hdr(Color c, float k) => Palette.Glow(c, k);

        static void BuildMaterials()
        {
            // Remove the Phase 2 placeholder materials (replaced below).
            foreach (var old in new[] { "NeuronGlow", "ChannelProtein", "AlgaeGlow", "MouseSoft" })
                AssetDatabase.DeleteAsset(Mats + old + ".mat");

            // Neuron: soma has a soft core glow; fibres darken toward their tips (depth); only the axon carries spikes.
            Mat("NeuronSoma", m =>
            {
                // translucent cell body: the nucleus inside shows through
                m.SetColor("_BaseColor", pal.neuronBody * 1.2f);
                m.SetColor("_RimColor", Hdr(pal.cyan, 1.3f)); m.SetFloat("_RimPower", 2.2f); m.SetFloat("_RimIntensity", 1.2f);
                m.SetColor("_CoreColor", Hdr(pal.cyan, 1.2f)); m.SetFloat("_CorePower", 2.2f); m.SetFloat("_CoreIdle", 0.14f);
                m.SetColor("_ActiveColor", Hdr(pal.cyan, 1.6f));
                m.SetFloat("_Alpha", 0.28f); m.SetFloat("_RimAlpha", 0.6f);
                Translucent(m);
            });
            Mat("NeuronNucleus", m =>
            {
                m.SetColor("_BaseColor", new Color(0.07f, 0.20f, 0.42f));
                m.SetColor("_RimColor", Hdr(pal.cyan, 1.0f)); m.SetFloat("_RimPower", 2.0f); m.SetFloat("_RimIntensity", 0.9f);
                m.SetColor("_CoreColor", Hdr(pal.cyan, 1.0f)); m.SetFloat("_CorePower", 1.6f); m.SetFloat("_CoreIdle", 0.12f);
                m.SetColor("_ActiveColor", Hdr(pal.cyan, 1.8f));
            });
            Mat("NeuronSpines", m =>
            {
                m.SetColor("_BaseColor", pal.neuronBody * 1.3f);
                m.SetColor("_RimColor", Hdr(pal.cyan, 1.2f)); m.SetFloat("_RimPower", 2.0f); m.SetFloat("_RimIntensity", 1.1f);
                m.SetColor("_ActiveColor", Hdr(pal.cyan, 1.4f));
            });
            Mat("NeuronTerminals", m =>
            {
                m.SetColor("_BaseColor", new Color(0.05f, 0.18f, 0.38f));
                m.SetColor("_RimColor", Hdr(pal.cyan, 1.5f)); m.SetFloat("_RimPower", 2.0f); m.SetFloat("_RimIntensity", 1.2f);
                m.SetColor("_SpikeColor", Hdr(pal.signal, 2.4f)); m.SetFloat("_SpikeStrength", 0.9f);
                m.SetFloat("_UseArrivalTime", 1f); m.SetFloat("_SpikeTimeWidth", 0.035f);
            });
            Mat("NeuronMyelin", m =>
            {
                // myelin sheath: pale, translucent; the spike glows faintly through it
                m.SetColor("_BaseColor", new Color(0.55f, 0.72f, 0.85f) * 0.4f);
                m.SetColor("_RimColor", new Color(0.8f, 0.95f, 1.0f) * 1.2f); m.SetFloat("_RimPower", 2.0f); m.SetFloat("_RimIntensity", 1.0f);
                m.SetFloat("_Alpha", 0.42f); m.SetFloat("_RimAlpha", 0.5f);
                Translucent(m);
            });
            Mat("NeuronAxon", m =>
            {
                m.SetColor("_BaseColor", pal.neuronBody); m.SetColor("_TipColor", pal.neuronTip);
                m.SetFloat("_GradientAmount", 0.85f); m.SetFloat("_GradientPower", 0.9f);
                m.SetColor("_RimColor", Hdr(pal.cyan, 1.2f)); m.SetFloat("_RimPower", 2.6f); m.SetFloat("_RimIntensity", 1.0f); m.SetFloat("_RimTipFade", 0.6f);
                m.SetColor("_SpikeColor", Hdr(pal.signal, 2.2f)); m.SetFloat("_SpikeStrength", 0.9f);
                m.SetFloat("_SpikeSpeed", 1.6f); m.SetFloat("_SpikeWidth", 0.016f);
                m.SetFloat("_UseArrivalTime", 1f); m.SetFloat("_SpikeTimeWidth", 0.018f);   // saltatory timing from UV2 (NeuronPyramidal)
            });
            Mat("NeuronDendrites", m =>
            {
                m.SetColor("_BaseColor", pal.neuronBody); m.SetColor("_TipColor", pal.neuronTip);
                m.SetFloat("_GradientAmount", 0.9f); m.SetFloat("_GradientPower", 0.8f);
                m.SetColor("_RimColor", Hdr(pal.cyan, 1.0f)); m.SetFloat("_RimPower", 2.6f); m.SetFloat("_RimIntensity", 0.9f); m.SetFloat("_RimTipFade", 0.7f);
                m.SetColor("_ActiveColor", Hdr(pal.cyan, 1.2f));
            });

            // Membrane and channel
            Mat("MembranePatch", m =>
            {
                m.SetColor("_BaseColor", pal.membrane * 0.55f);
                m.SetColor("_RimColor", Hdr(pal.cyan, 1.1f)); m.SetFloat("_RimPower", 1.8f); m.SetFloat("_RimIntensity", 1.0f);
                m.SetFloat("_Alpha", 0.22f); m.SetFloat("_RimAlpha", 0.7f);
                Translucent(m);
            });
            Mat("ChannelHalfA", m =>
            {
                m.SetColor("_BaseColor", pal.channelA);
                m.SetColor("_RimColor", Hdr(pal.blueLight, 1.1f)); m.SetFloat("_RimPower", 2.2f); m.SetFloat("_RimIntensity", 1.1f);
            });
            Mat("ChannelHalfB", m =>
            {
                m.SetColor("_BaseColor", pal.channelB);
                m.SetColor("_RimColor", Hdr(pal.cyan, 1.1f)); m.SetFloat("_RimPower", 2.2f); m.SetFloat("_RimIntensity", 1.1f);
            });

            // Algae: green body, lighter flagella, clearly red eyespot
            Mat("AlgaeBody", m =>
            {
                m.SetColor("_BaseColor", pal.algaeGreen);
                m.SetColor("_RimColor", new Color(0.55f, 1f, 0.5f) * 1.1f); m.SetFloat("_RimPower", 2.4f); m.SetFloat("_RimIntensity", 0.9f);
            });
            Mat("AlgaeFlagella", m =>
            {
                m.SetColor("_BaseColor", pal.algaeLight);
                m.SetColor("_RimColor", new Color(0.7f, 1f, 0.6f)); m.SetFloat("_RimPower", 2f); m.SetFloat("_RimIntensity", 0.8f);
            });
            Mat("AlgaeEyespot", m =>
            {
                m.SetColor("_BaseColor", pal.eyespotRed);
                m.SetColor("_RimColor", Hdr(pal.eyespotRed, 1.2f)); m.SetFloat("_RimPower", 2f); m.SetFloat("_RimIntensity", 0.9f);
                m.SetColor("_CoreColor", Hdr(pal.eyespotRed, 1.6f)); m.SetFloat("_CorePower", 1.2f); m.SetFloat("_CoreIdle", 0.8f);
            });

            // Mouse: light warm body for contrast on the dark floor, pink details, dark eyes
            Mat("MouseFur", m =>
            {
                m.SetColor("_BaseColor", pal.mouseFur);
                m.SetColor("_RimColor", new Color(0.85f, 0.92f, 1f) * 1.2f); m.SetFloat("_RimPower", 2.6f); m.SetFloat("_RimIntensity", 0.9f);
            });
            Mat("MousePink", m =>
            {
                m.SetColor("_BaseColor", pal.mousePink);
                m.SetColor("_RimColor", new Color(1f, 0.85f, 0.9f)); m.SetFloat("_RimPower", 2.6f); m.SetFloat("_RimIntensity", 0.7f);
            });
            Mat("MouseEye", m =>
            {
                m.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.03f));
                m.SetColor("_RimColor", new Color(0.6f, 0.7f, 0.9f)); m.SetFloat("_RimPower", 3f); m.SetFloat("_RimIntensity", 0.8f);
            });

            // Wand, dial and beam. Blue appears only while the light is on.
            Mat("WandBody", m =>
            {
                m.SetColor("_BaseColor", pal.neutralGrey);
                m.SetColor("_RimColor", new Color(0.75f, 0.8f, 0.9f)); m.SetFloat("_RimPower", 2.4f); m.SetFloat("_RimIntensity", 0.8f);
            });
            Mat("WandTip", m =>
            {
                m.SetColor("_BaseColor", new Color(0.05f, 0.07f, 0.12f));
                m.SetColor("_RimColor", new Color(0.6f, 0.7f, 0.9f)); m.SetFloat("_RimPower", 2.4f); m.SetFloat("_RimIntensity", 0.6f);
                m.SetColor("_ActiveColor", Hdr(pal.blueLight, 4f));
            });
            Mat("LightBeam", m =>
            {
                m.SetColor("_BaseColor", Hdr(pal.blueLight, 2.2f));
                m.SetColor("_RimColor", Hdr(pal.blueLight, 2.0f)); m.SetFloat("_RimPower", 1.4f); m.SetFloat("_RimIntensity", 0.6f);
                m.SetFloat("_Alpha", 0.12f); m.SetFloat("_RimAlpha", 0.35f);
                Translucent(m, additive: true, cullOff: true);
            });
            Mat("DialGlow", m =>
            {
                m.SetColor("_BaseColor", pal.neutralGrey * 0.8f);
                m.SetColor("_RimColor", new Color(0.75f, 0.8f, 0.9f)); m.SetFloat("_RimPower", 2.4f); m.SetFloat("_RimIntensity", 0.8f);
                m.SetColor("_CoreColor", Hdr(pal.blueLight, 1.0f)); m.SetFloat("_CorePower", 1f); m.SetFloat("_CoreIdle", 0.0f);
            });

            // Causal Lab: cell groups, pathways, behaviour monitor (light only on what is active)
            Mat("CircuitNode", m =>
            {
                m.SetColor("_BaseColor", pal.neuronBody);
                m.SetColor("_RimColor", Hdr(pal.cyan, 1.1f)); m.SetFloat("_RimPower", 3.4f); m.SetFloat("_RimIntensity", 0.8f);
                m.SetColor("_CoreColor", Hdr(pal.cyan, 1.2f)); m.SetFloat("_CorePower", 2f); m.SetFloat("_CoreIdle", 0.0f);
                m.SetColor("_ActiveColor", Hdr(pal.cyan, 1.6f));
            });
            Mat("CircuitEdge", m =>
            {
                m.SetColor("_BaseColor", new Color(0.02f, 0.07f, 0.16f));
                m.SetColor("_RimColor", Hdr(pal.cyan, 1.0f)); m.SetFloat("_RimPower", 2.4f); m.SetFloat("_RimIntensity", 1.0f);
                m.SetColor("_ActiveColor", Hdr(pal.cyan, 2.0f));
                m.SetColor("_PulseColor", Hdr(pal.signal, 3.0f)); m.SetFloat("_PulseWidth", 0.14f);
            });
            Mat("MonitorGlass", m =>
            {
                m.SetColor("_BaseColor", pal.membrane * 0.4f);
                m.SetColor("_RimColor", Hdr(pal.cyan, 1.0f)); m.SetFloat("_RimPower", 1.6f); m.SetFloat("_RimIntensity", 1.0f);
                m.SetColor("_ActiveColor", Hdr(pal.cyan, 1.4f));
                m.SetFloat("_Alpha", 0.10f); m.SetFloat("_RimAlpha", 0.55f);
                Translucent(m, cullOff: true);
            });
            Mat("MonitorFloor", m =>
            {
                m.SetColor("_BaseColor", new Color(0.18f, 0.2f, 0.24f));
                m.SetColor("_RimColor", new Color(0.7f, 0.8f, 0.9f)); m.SetFloat("_RimPower", 2.5f); m.SetFloat("_RimIntensity", 0.7f);
            });

            // Controllers: neutral grey (the template's own materials are not edited; the rig variant overrides them)
            Mat("ControllerGrey", m =>
            {
                m.SetColor("_BaseColor", new Color(0.30f, 0.31f, 0.33f)); m.SetFloat("_Smoothness", 0.25f);
                m.SetFloat("_Metallic", 0f);
            }, Shader.Find("Universal Render Pipeline/Lit"));

            // Darker floor so pale things stand out
            var floor = AssetDatabase.LoadAssetAtPath<Material>(Mats + "FloorDark.mat");
            if (floor != null) { floor.SetColor("_BaseColor", new Color(0.008f, 0.012f, 0.026f)); floor.SetFloat("_Smoothness", 0.15f); EditorUtility.SetDirty(floor); }
            AssetDatabase.SaveAssets();
        }

        static Material M(string name) => AssetDatabase.LoadAssetAtPath<Material>(Mats + name + ".mat");

        // ---------------------------------------------------------------- generated meshes
        static void BuildMeshes()
        {
            SaveMesh(MembraneSlab(0.46f, 1.7f, 0.6f, 56), "MembranePatch");
            SaveMesh(BeamCone(0.012f, 0.14f, 20), "BeamCone");
        }

        static void SaveMesh(Mesh mesh, string name)
        {
            string path = Models + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) { existing.Clear(); EditorUtility.CopySerialized(mesh, existing); EditorUtility.SetDirty(existing); }
            else AssetDatabase.CreateAsset(mesh, path);
        }

        /// <summary>Flat ring of lipid membrane: hole radius r0, outer radius r1, thickness t (along Y).</summary>
        static Mesh MembraneSlab(float r0, float r1, float t, int seg)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            float h = t * 0.5f;
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int k = 0; k < 4; k++) uv.Add(Vector2.zero);
                tri.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            for (int s = 0; s < seg; s++)
            {
                float a0 = s / (float)seg * Mathf.PI * 2f, a1 = (s + 1) / (float)seg * Mathf.PI * 2f;
                Vector3 o0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), o1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                // top (+Y), bottom (-Y), outer wall, inner wall (winding chosen so normals face outward)
                Quad(o0 * r0 + Vector3.up * h, o1 * r0 + Vector3.up * h, o1 * r1 + Vector3.up * h, o0 * r1 + Vector3.up * h);
                Quad(o0 * r0 - Vector3.up * h, o0 * r1 - Vector3.up * h, o1 * r1 - Vector3.up * h, o1 * r0 - Vector3.up * h);
                Quad(o0 * r1 - Vector3.up * h, o0 * r1 + Vector3.up * h, o1 * r1 + Vector3.up * h, o1 * r1 - Vector3.up * h);
                Quad(o0 * r0 - Vector3.up * h, o1 * r0 - Vector3.up * h, o1 * r0 + Vector3.up * h, o0 * r0 + Vector3.up * h);
            }
            var m = new Mesh { name = "MembranePatch" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Open cone along +Z from z=0 (radius r0) to z=1 (radius r1): the light beam.</summary>
        static Mesh BeamCone(float r0, float r1, int seg)
        {
            var v = new List<Vector3>(); var tri = new List<int>(); var uv = new List<Vector2>();
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                v.Add(dir * r0); uv.Add(Vector2.zero);
                v.Add(dir * r1 + Vector3.forward); uv.Add(Vector2.zero);
            }
            for (int s = 0; s < seg; s++)
            {
                int i = s * 2;
                tri.AddRange(new[] { i, i + 1, i + 3, i, i + 3, i + 2 });
            }
            var m = new Mesh { name = "BeamCone" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ---------------------------------------------------------------- model prefabs
        static GameObject Fbx(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(Models + name + ".fbx");

        static GameObject SavePrefab(GameObject root, string name)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + name + ".prefab");
            Object.DestroyImmediate(root);
            return p;
        }

        static void SetMats(GameObject root, System.Func<string, Material> pick)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var m = pick(r.name);
                if (m != null) r.sharedMaterial = m;
            }
        }

        static Transform Find(GameObject root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[Light Switch] Field {field} not found on {target.GetType().Name}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }

        static void BuildModelPrefabs()
        {
            // Neuron: three parts, one light-target collider (the neuron lights up when the wand beam hits it)
            var neuron = new GameObject("Neuron");
            ConfigureImporter(Models + "NeuronPyramidal.fbx");
            var nm = (GameObject)PrefabUtility.InstantiatePrefab(Fbx("NeuronPyramidal")); nm.name = "Model"; nm.transform.SetParent(neuron.transform, false);
            SetMats(neuron, n => n.Contains("Soma") ? M("NeuronSoma") : n.Contains("Nucleus") ? M("NeuronNucleus") : n.Contains("Dendrite") ? M("NeuronDendrites")
                                : n.Contains("Spine") ? M("NeuronSpines") : n.Contains("Terminal") ? M("NeuronTerminals") : n.Contains("Myelin") ? M("NeuronMyelin")
                                : n.Contains("Axon") ? M("NeuronAxon") : null);
            // light-target collider around the soma and the dendritic tree (the part the wand light can hit)
            var cellBounds = new Bounds(Find(neuron, "NeuronPyr_Soma").GetComponent<Renderer>().bounds.center, Vector3.zero);
            cellBounds.Encapsulate(Find(neuron, "NeuronPyr_Soma").GetComponent<Renderer>().bounds);
            cellBounds.Encapsulate(Find(neuron, "NeuronPyr_Dendrites").GetComponent<Renderer>().bounds);
            var col = neuron.AddComponent<SphereCollider>(); col.isTrigger = true;
            col.center = neuron.transform.InverseTransformPoint(cellBounds.center);
            col.radius = Mathf.Max(cellBounds.extents.x, cellBounds.extents.y, cellBounds.extents.z) * 1.02f;
            var cell = neuron.AddComponent<NeuronCell>();
            Set(cell, "somaRenderer", Find(neuron, "NeuronPyr_Soma").GetComponent<Renderer>());
            Set(cell, "dendriteRenderer", Find(neuron, "NeuronPyr_Dendrites").GetComponent<Renderer>());
            Set(cell, "nucleusRenderer", Find(neuron, "NeuronPyr_Nucleus").GetComponent<Renderer>());
            Set(cell, "spinesRenderer", Find(neuron, "NeuronPyr_Spines").GetComponent<Renderer>());
            Set(cell, "somaPoint", Find(neuron, "NeuronPyr_Soma"));
            SavePrefab(neuron, "Neuron");

            // Algae
            var algae = new GameObject("Algae");
            var am = (GameObject)PrefabUtility.InstantiatePrefab(Fbx("Algae")); am.name = "Model"; am.transform.SetParent(algae.transform, false);
            SetMats(algae, n => n.Contains("Eyespot") ? M("AlgaeEyespot") : n.Contains("Flagell") ? M("AlgaeFlagella") : M("AlgaeBody"));
            SavePrefab(algae, "Algae");

            // Mouse
            var mouse = new GameObject("Mouse");
            var mm = (GameObject)PrefabUtility.InstantiatePrefab(Fbx("Mouse_Stylised")); mm.name = "Model"; mm.transform.SetParent(mouse.transform, false);
            SetMats(mouse, n => n.Contains("Eye") ? M("MouseEye") : (n.Contains("Body") || n.Contains("Head")) ? M("MouseFur") : M("MousePink"));
            SavePrefab(mouse, "Mouse");

            // Channel in a membrane patch: halves always visible, tiny seam gap between them even when closed
            var patch = new GameObject("ChannelPatch");
            var mem = new GameObject("Membrane", typeof(MeshFilter), typeof(MeshRenderer)); mem.transform.SetParent(patch.transform, false);
            mem.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Models + "MembranePatch.asset");
            mem.GetComponent<MeshRenderer>().sharedMaterial = M("MembranePatch");
            mem.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var cm = (GameObject)PrefabUtility.InstantiatePrefab(Fbx("Channel")); cm.name = "Channel"; cm.transform.SetParent(patch.transform, false);
            SetMats(cm, n => n.Contains("PosX") ? M("ChannelHalfA") : M("ChannelHalfB"));
            Find(cm, "Channel_Half_PosX").localPosition = new Vector3(0.012f, 0, 0);
            Find(cm, "Channel_Half_NegX").localPosition = new Vector3(-0.012f, 0, 0);
            SavePrefab(patch, "ChannelPatch");
        }

        /// <summary>Model import settings for the hero models: no materials, no animation, no cameras or lights.</summary>
        static void ConfigureImporter(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) { Debug.LogError("[Light Switch] Model not found: " + path); return; }
            bool changed = imp.materialImportMode != ModelImporterMaterialImportMode.None || imp.importAnimation || imp.isReadable;
            if (!changed) return;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importAnimation = false; imp.importBlendShapes = false; imp.importCameras = false; imp.importLights = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.isReadable = false; imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.SaveAndReimport();
        }

        static void BuildInfoPanelPrefab()
        {
            var panel = InfoPanel.Build(pal, "InfoPanel", "Light Switch",
                "Welcome. This demo shows how light can switch nerve cells on.\n\nMove: push a thumbstick forward, aim at the floor, release.\nTurn: flick a thumbstick left or right.");
            PrefabUtility.SaveAsPrefabAsset(panel.gameObject, Prefabs + "InfoPanel.prefab");
            Object.DestroyImmediate(panel.gameObject);
        }

        // ---------------------------------------------------------------- rig look (controllers neutral grey)
        static void BuildRigVariantLook()
        {
            string path = Prefabs + "LightSwitchRig.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var grey = M("ControllerGrey");
            int changed = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!IsUnder(r.transform, "UniversalController")) continue;
                var so = new SerializedObject(r);
                var arr = so.FindProperty("m_Materials");
                for (int i = 0; i < arr.arraySize; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = grey;
                so.ApplyModifiedProperties();
                changed++;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[Light Switch] Controller renderers set to grey: {changed}");
        }

        static bool IsUnder(Transform t, string ancestorName)
        {
            for (var p = t; p != null; p = p.parent) if (p.name == ancestorName) return true;
            return false;
        }

        // ---------------------------------------------------------------- wand and dial
        static void BuildWandAndDialPrefabs()
        {
            // --- Light wand: handle, glowing tip (only when on), translucent beam
            var wand = new GameObject("LightWand");
            var rb = wand.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var cap = wand.AddComponent<CapsuleCollider>(); cap.direction = 2; cap.radius = 0.035f; cap.height = 0.32f; cap.center = new Vector3(0, 0, 0.04f);

            var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder); handle.name = "Handle";
            Object.DestroyImmediate(handle.GetComponent<Collider>());
            handle.transform.SetParent(wand.transform, false);
            handle.transform.localRotation = Quaternion.Euler(90, 0, 0); handle.transform.localScale = new Vector3(0.032f, 0.11f, 0.032f); handle.transform.localPosition = new Vector3(0, 0, -0.02f);
            handle.GetComponent<MeshRenderer>().sharedMaterial = M("WandBody");

            var tipGo = GameObject.CreatePrimitive(PrimitiveType.Sphere); tipGo.name = "Tip";
            Object.DestroyImmediate(tipGo.GetComponent<Collider>());
            tipGo.transform.SetParent(wand.transform, false);
            tipGo.transform.localPosition = new Vector3(0, 0, 0.115f); tipGo.transform.localScale = Vector3.one * 0.05f;
            tipGo.GetComponent<MeshRenderer>().sharedMaterial = M("WandTip");

            var tipPoint = new GameObject("TipPoint").transform; tipPoint.SetParent(wand.transform, false); tipPoint.localPosition = new Vector3(0, 0, 0.15f);

            var beam = new GameObject("Beam", typeof(MeshFilter), typeof(MeshRenderer));
            beam.transform.SetParent(tipPoint, false);
            beam.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Models + "BeamCone.asset");
            var br = beam.GetComponent<MeshRenderer>(); br.sharedMaterial = M("LightBeam"); br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; br.enabled = false;

            var grab = wand.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            var lw = wand.AddComponent<LightWand>();
            Set(lw, "tip", tipPoint);
            Set(lw, "tipRenderer", tipGo.GetComponent<Renderer>());
            Set(lw, "beamRenderer", br);
            SavePrefab(wand, "LightWand");

            // --- Pulse-rate dial: knob turns around local Y; the root is tilted toward the player in the scene
            var dial = new GameObject("PulseDial");
            var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder); baseGo.name = "Base";
            Object.DestroyImmediate(baseGo.GetComponent<Collider>());
            baseGo.transform.SetParent(dial.transform, false);
            baseGo.transform.localScale = new Vector3(0.40f, 0.012f, 0.40f); baseGo.transform.localPosition = new Vector3(0, -0.012f, 0);
            baseGo.GetComponent<MeshRenderer>().sharedMaterial = M("WandBody");

            var handleGo = new GameObject("Handle"); handleGo.transform.SetParent(dial.transform, false);
            var knobBody = GameObject.CreatePrimitive(PrimitiveType.Cylinder); knobBody.name = "KnobBody";
            Object.DestroyImmediate(knobBody.GetComponent<Collider>());
            knobBody.transform.SetParent(handleGo.transform, false);
            knobBody.transform.localScale = new Vector3(0.17f, 0.022f, 0.17f); knobBody.transform.localPosition = new Vector3(0, 0.02f, 0);
            knobBody.GetComponent<MeshRenderer>().sharedMaterial = M("DialGlow");
            var notch = GameObject.CreatePrimitive(PrimitiveType.Cube); notch.name = "Notch";
            Object.DestroyImmediate(notch.GetComponent<Collider>());
            notch.transform.SetParent(handleGo.transform, false);
            notch.transform.localScale = new Vector3(0.018f, 0.014f, 0.07f); notch.transform.localPosition = new Vector3(0, 0.036f, 0.055f);
            notch.GetComponent<MeshRenderer>().sharedMaterial = M("WandTip");

            // tick labels around the knob (12 o'clock = middle, -75 to +75 degrees)
            string[] labels = { "5", "10", "20", "30" };
            for (int i = 0; i < 4; i++)
            {
                float ang = Mathf.Lerp(-75f, 75f, i / 3f) * Mathf.Deg2Rad;
                var lab = new GameObject("Label " + labels[i]);
                lab.transform.SetParent(dial.transform, false);
                lab.transform.localPosition = new Vector3(Mathf.Sin(ang), 0.003f, Mathf.Cos(ang)) * 0.15f;
                lab.transform.localRotation = Quaternion.Euler(90, 0, 0);
                var tmp = lab.AddComponent<TMPro.TextMeshPro>();
                tmp.text = labels[i]; tmp.fontSize = 0.75f; tmp.alignment = TMPro.TextAlignmentOptions.Center;
                tmp.color = pal.textPrimary; tmp.fontStyle = TMPro.FontStyles.Bold;
                tmp.rectTransform.sizeDelta = new Vector2(0.2f, 0.1f);
            }

            var knob = dial.AddComponent<Unity.VRTemplate.XRKnob>();
            var kso = new SerializedObject(knob);
            kso.FindProperty("m_Handle").objectReferenceValue = handleGo.transform;
            kso.FindProperty("m_Value").floatValue = 1f / 3f;
            kso.FindProperty("m_ClampedMotion").boolValue = true;
            kso.FindProperty("m_MinAngle").floatValue = -75f;
            kso.FindProperty("m_MaxAngle").floatValue = 75f;
            kso.FindProperty("m_AngleIncrement").floatValue = 50f;          // snaps to -75, -25, 25, 75
            kso.FindProperty("m_PositionTrackedRadius").floatValue = 0.12f;
            kso.ApplyModifiedProperties();
            var kcol = dial.AddComponent<SphereCollider>(); kcol.radius = 0.2f; kcol.center = new Vector3(0, 0.03f, 0);

            var pd = dial.AddComponent<PulseRateDial>();
            var rate = new GameObject("RateLabel"); rate.transform.SetParent(dial.transform, false);
            var rt = rate.AddComponent<TMPro.TextMeshPro>();
            rt.fontSize = 0.55f; rt.alignment = TMPro.TextAlignmentOptions.Center; rt.color = pal.cyan; rt.fontStyle = TMPro.FontStyles.Bold; rt.text = "10 /s";
            rt.rectTransform.sizeDelta = new Vector2(0.2f, 0.08f);
            rate.transform.localPosition = new Vector3(0, 0.043f, -0.01f);        // on the knob face
            rate.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Set(pd, "knob", knob);
            Set(pd, "label", rt);
            SavePrefab(dial, "PulseDial");
        }

        // ---------------------------------------------------------------- scene helper (used by the scene builders)
        public static void ApplyLook(UnityEngine.SceneManagement.Scene scene)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.06f, 0.075f, 0.11f);
            foreach (var l in Object.FindObjectsByType<Light>())
                if (l.name == "Soft Light") { l.color = new Color(0.85f, 0.9f, 1f); l.intensity = 0.7f; }
        }
    }
}
