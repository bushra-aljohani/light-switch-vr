using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightSwitch.EditorTools
{
    /// <summary>
    /// Menu "Tools / Light Switch / Build / Build Lab Bench": builds the NEW scene Assets/_Project/Scenes/CausalLabBench.unity (bright lab room with a bench).
    /// It starts from a copy of the Foundation scene and never touches CausalLab.unity. Layout (user at the origin, looking along +Z):
    ///   back wall left = evidence board, back wall right = partner (orb + bubble), above the bench = circuit hologram,
    ///   bench (left to right) = light dial, tone bell, prediction slot with two cards, "Learned" and "Control" chambers, the light wand in front.
    /// </summary>
    public static class BenchBuilder
    {
        const string SceneDir = "Assets/_Project/Scenes/";
        const string MatDir = "Assets/_Project/Art/Materials/Bench/";
        const float TopY = 0.92f;          // bench surface height
        const float ItemZ = 0.62f;         // depth of the tools on the bench

        static Palette Pal => AssetDatabase.LoadAssetAtPath<Palette>("Assets/_Project/Data/Palette.asset");

        // ------------------------------------------------------------------ small helpers
        static void Ref(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[Bench] field {field} not found on {target.GetType().Name}"); return; }
            p.objectReferenceValue = value; so.ApplyModifiedProperties();
        }
        static void Bool(Object target, string field, bool v)
        {
            var so = new SerializedObject(target); var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[Bench] field {field} not found on {target.GetType().Name}"); return; }
            p.boolValue = v; so.ApplyModifiedProperties();
        }

        static void Float(Object target, string field, float v)
        {
            var so = new SerializedObject(target); var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[Bench] field {field} not found on {target.GetType().Name}"); return; }
            p.floatValue = v; so.ApplyModifiedProperties();
        }

        static Material Mat(string name, Shader shader, System.Action<Material> setup)
        {
            System.IO.Directory.CreateDirectory(MatDir);
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            setup(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Lit(string name, Color c, float smooth = 0.35f, float metal = 0f)
        {
            return Mat(name, Shader.Find("Universal Render Pipeline/Lit"), m =>
            {
                m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            });
        }

        static void MakeTransparent(Material m, Color c)
        {
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        static Material Glass(string name, Color c, float smooth = 0.9f)
        {
            return Mat(name, Shader.Find("Universal Render Pipeline/Lit"), m =>
            {
                MakeTransparent(m, c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);
            });
        }

        static Material UnlitTransparent(string name, Color c)
        {
            return Mat(name, Shader.Find("Universal Render Pipeline/Unlit"), m => MakeTransparent(m, c));
        }

        static Material Unlit(string name, Color c)
        {
            return Mat(name, Shader.Find("Universal Render Pipeline/Unlit"), m => m.SetColor("_BaseColor", c));
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos; go.transform.localScale = scale;
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static Transform Empty(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false); t.localPosition = pos;
            return t;
        }

        static GameObject EmptyGo(string name, Transform parent, Vector3 pos) => Empty(name, parent, pos).gameObject;

        static TextMeshPro Caption(string text, Transform parent, Vector3 pos)
        {
            var go = new GameObject("Caption " + text);
            go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);       // lies on the bench, readable from the player's side
            var t = go.AddComponent<TextMeshPro>();
            t.text = text; t.fontSize = 0.28f; t.alignment = TextAlignmentOptions.Center; t.color = new Color(0.22f, 0.27f, 0.33f);
            t.fontStyle = FontStyles.Bold; t.rectTransform.sizeDelta = new Vector2(0.4f, 0.06f);
            return t;
        }

        // ------------------------------------------------------------------ the menu command
        [MenuItem("Tools/Light Switch/Build/Build Lab Bench")]
        public static void Build()
        {
            if (Application.isPlaying) { Debug.LogError("[Bench] Stop Play mode first."); return; }
            var pal = BenchPalette();

            // ---- scene from Foundation (CausalLab.unity is never opened for writing)
            foreach (var rc in Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>(FindObjectsInactive.Include)) rc.enabled = false;
            var fnd = EditorSceneManager.OpenScene(SceneDir + "Foundation.unity", OpenSceneMode.Single);
            EditorSceneManager.SaveScene(fnd, SceneDir + "CausalLabBench.unity", false);
            var scene = SceneManager.GetActiveScene();
            var oldPanel = Object.FindAnyObjectByType<InfoPanel>();
            if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);

            BuildLook(scene);
            var root = new GameObject("Lab Bench").transform;
            BuildRoom(root);
            BuildBench(root);

            // ---- the tools
            var dial = BuildDial(root, new Vector3(-0.66f, TopY, ItemZ));
            var bell = BuildBell(root, new Vector3(-0.40f, TopY, ItemZ));
            BuildSlotAndCards(root, new Vector3(-0.15f, TopY, ItemZ), out var slot);
            var learned = BuildChamber(root, new Vector3(0.12f, TopY, ItemZ), false);
            var control = BuildChamber(root, new Vector3(0.46f, TopY, ItemZ), true);
            Caption("Light dial", root, new Vector3(-0.66f, TopY + 0.017f, 0.41f));
            Caption("Tone bell", root, new Vector3(-0.40f, TopY + 0.017f, 0.41f));
            Caption("Prediction", root, new Vector3(-0.15f, TopY + 0.017f, 0.41f));
            Caption("Learned", root, new Vector3(0.12f, TopY + 0.017f, 0.41f));
            Caption("Control", root, new Vector3(0.46f, TopY + 0.017f, 0.41f));

            // wand: lying at the bottom centre of the bench, ready to grab
            var wandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/LightWand.prefab");
            var wandGo = (GameObject)PrefabUtility.InstantiatePrefab(wandPrefab, scene);
            wandGo.transform.position = new Vector3(0.80f, TopY + 0.34f, 1.16f);
            wandGo.transform.rotation = Quaternion.Euler(-20f, -80f, 0f);       // rests in its holder at the back right of the bench (inside the picture), pointing at the hologram
            var wrb = wandGo.GetComponent<Rigidbody>();             // floats where it is let go (zero gravity), so it is never lost or hidden in the bench
            Float(wandGo.GetComponent<LightWand>(), "beamRadius", 0.05f);    // a narrower beam: chambers and cards on the bench do not block it
            if (wrb != null) { wrb.useGravity = false; wrb.linearDamping = 4f; wrb.angularDamping = 6f; }
            // a normal (not additive) beam, so the soft blue beam can be seen on the bright wall
            var beamMat = CopyOrganic("BenchBeam", "LightBeam", m =>
            {
                m.SetColor("_BaseColor", new Color(0.08f, 0.34f, 1f)); m.SetColor("_RimColor", new Color(0.1f, 0.4f, 1f));
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            });
            var lwSo = new SerializedObject(wandGo.GetComponent<LightWand>());
            var beamR = lwSo.FindProperty("beamRenderer").objectReferenceValue as Renderer;
            if (beamR != null) { beamR.sharedMaterial = beamMat; EditorUtility.SetDirty(beamR); }
            var stand = Lit("WandStand", new Color(0.55f, 0.6f, 0.66f), 0.4f);
            Prim(PrimitiveType.Cylinder, "Wand stand post", root, new Vector3(0.80f, TopY + 0.16f, 1.16f), new Vector3(0.012f, 0.16f, 0.012f), stand);
            Prim(PrimitiveType.Cylinder, "Wand stand foot", root, new Vector3(0.80f, TopY + 0.006f, 1.16f), new Vector3(0.09f, 0.006f, 0.09f), stand);
            Prim(PrimitiveType.Cube, "Wand holder cradle", root, new Vector3(0.80f, TopY + 0.31f, 1.16f), new Vector3(0.05f, 0.012f, 0.05f), stand);
            Caption("Light wand", root, new Vector3(0.80f, TopY + 0.017f, 1.36f));

            // ---- hologram (circuit)
            var holo = BuildHologram(root, pal, out var circuit, out var monitor, learned, control);

            // ---- lab controller (benchMode: classic panels are built but hidden)
            var labGo = new GameObject("Causal Lab Bench");
            var lab = labGo.AddComponent<CausalLabController>();
            Ref(lab, "kgJson", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/kg.json"));
            Ref(lab, "presetsJson", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/qa_presets.json"));
            Ref(lab, "palette", pal);
            Ref(lab, "circuit", circuit);
            Ref(lab, "wand", wandGo.GetComponent<LightWand>());
            Bool(lab, "benchMode", true);

            // ---- wall: board and partner
            var board = new GameObject("Evidence Board", typeof(RectTransform));
            board.transform.SetParent(root, false);
            board.transform.localPosition = new Vector3(-1.15f, 2.00f, 2.06f);   // (localPosition: a RectTransform ignores position set before its size exists)
            board.transform.localScale = Vector3.one;
            var boardC = board.AddComponent<BenchBoard>();
            boardC.SetPose(new Vector3(-1.15f, 2.00f, 2.06f));
            board.transform.localScale = Vector3.one;

            var partnerGo = new GameObject("Lab Partner");
            partnerGo.transform.SetParent(root, false);
            partnerGo.transform.position = new Vector3(1.05f, 1.94f, 2.04f);
            var partner = partnerGo.AddComponent<BenchPartner>();
            Ref(partner, "orbMaterial", Unlit("PartnerOrb", new Color(0.5f, 0.82f, 0.98f)));
            Ref(partner, "eyeMaterial", Unlit("PartnerEye", new Color(0.1f, 0.2f, 0.34f)));

            // ---- guide
            var guideGo = new GameObject("Bench Guide");
            guideGo.transform.SetParent(root, false);
            var guide = guideGo.AddComponent<BenchGuide>();
            Ref(guide, "dialAnchor", Empty("Anchor dial", root, new Vector3(-0.66f, TopY + 0.13f, ItemZ)));
            Ref(guide, "bellAnchor", Empty("Anchor bell", root, new Vector3(-0.40f, TopY + 0.17f, ItemZ)));
            Ref(guide, "slotAnchor", Empty("Anchor slot", root, new Vector3(-0.15f, TopY + 0.17f, ItemZ)));
            Ref(guide, "learnedAnchor", Empty("Anchor learned", root, new Vector3(0.12f, TopY + 0.27f, ItemZ)));
            Ref(guide, "controlAnchor", Empty("Anchor control", root, new Vector3(0.46f, TopY + 0.27f, ItemZ)));
            Ref(guide, "hologramAnchor", Empty("Anchor hologram", root, new Vector3(0f, 1.47f, 1.30f)));
            Ref(guide, "linePosition", Empty("Guide line position", root, new Vector3(0f, 1.60f, 1.30f)));
            Ref(guide, "wandAnchor", Empty("Anchor wand", root, new Vector3(0.80f, TopY + 0.50f, 1.16f)));

            // ---- bench controller wiring
            var bc = labGo.AddComponent<BenchController>();
            Ref(bc, "lab", lab); Ref(bc, "dial", dial); Ref(bc, "bell", bell); Ref(bc, "slot", slot); Ref(bc, "monitor", monitor);
            Ref(bc, "wand", wandGo.GetComponent<LightWand>());
            var introC = labGo.AddComponent<BenchIntro>();
            Ref(bc, "intro", introC); Ref(bc, "palette", pal);
            Ref(bc, "board", boardC); Ref(bc, "partner", partner); Ref(bc, "guide", guide); Ref(bc, "circuit", circuit);

            // ---- VR keyboard: the official XRI Spatial Keyboard sample's manager (used only when a headset is active)
            foreach (var g in AssetDatabase.FindAssets("XRI Global Keyboard Manager t:Prefab"))
            {
                var kp = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                if (kp != null) { var kgo = (GameObject)PrefabUtility.InstantiatePrefab(kp, scene); kgo.name = "XRI Global Keyboard Manager"; break; }
            }

            // ---- Demo Mode (Editor / desktop only)
            var demo = labGo.AddComponent<BenchDemoMode>();
            Ref(demo, "lab", lab);
            var rig = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            Ref(demo, "cameraRig", rig != null ? rig.transform : null);

            // Persistent, bench-only art references are reapplied after procedural regeneration.
            BenchPresentationSetup.ApplyToScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Bench] CausalLabBench.unity built.");
        }

        /// <summary>A copy of the Palette for the bench: the blue of the lit group is a more saturated blue, so it stays blue on a bright background after tonemapping.</summary>
        static Palette BenchPalette()
        {
            const string dst = "Assets/_Project/Data/BenchPalette.asset";
            if (AssetDatabase.LoadAssetAtPath<Palette>(dst) == null) AssetDatabase.CopyAsset("Assets/_Project/Data/Palette.asset", dst);
            var p = AssetDatabase.LoadAssetAtPath<Palette>(dst);
            p.blueLight = new Color(0.05f, 0.36f, 1f);
            EditorUtility.SetDirty(p);
            return p;
        }

        static void AddToBuildSettings()
        {
            string path = SceneDir + "CausalLabBench.unity";
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == path))
            {
                int at = list.FindIndex(s => s.path.EndsWith("CausalLab.unity"));
                list.Insert(at >= 0 ? at + 1 : list.Count, new EditorBuildSettingsScene(path, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
        }

        // ------------------------------------------------------------------ look: bright room, HDR, bloom
        static void BuildLook(Scene scene)
        {
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.60f, 0.63f, 0.69f);
            RenderSettings.skybox = null;
            foreach (var n in new[] { "Floating Dust", "Floor Glow Rim" }) { var g = GameObject.Find(n); if (g != null) Object.DestroyImmediate(g); }
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (l.name == "Soft Light")
                {
                    l.color = new Color(1f, 0.97f, 0.92f); l.intensity = 1.0f; l.shadows = LightShadows.None;
                    l.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
                }
            var floor = GameObject.Find("Floor (Teleport Area)");
            if (floor != null)
            {
                foreach (var r in floor.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Lit("RoomFloor", new Color(0.74f, 0.77f, 0.81f), 0.45f);
            }
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.9f, 0.92f, 0.95f); }

            // HDR on, so bright emission (the lit group, the beam, the wand tip) can bloom
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null && !urp.supportsHDR) { urp.supportsHDR = true; EditorUtility.SetDirty(urp); Debug.Log("[Bench] HDR switched on in " + urp.name); }
            for (int i = 0; i < QualitySettings.names.Length; i++)
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset q && !q.supportsHDR) { q.supportsHDR = true; EditorUtility.SetDirty(q); }

            // volume: soft bloom that only catches HDR-bright things, neutral tonemapping
            const string vpath = "Assets/_Project/Data/BenchVolume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(vpath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, vpath);
                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(1.05f); bloom.intensity.Override(0.55f); bloom.scatter.Override(0.55f);
                var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
                foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
                EditorUtility.SetDirty(profile);
            }
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None)) v.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ room and bench
        static void BuildRoom(Transform root)
        {
            var wall = Lit("RoomWall", new Color(0.90f, 0.92f, 0.95f), 0.15f);
            var band = Lit("RoomWallBand", new Color(0.78f, 0.82f, 0.87f), 0.2f);
            var ceil = Lit("RoomCeiling", new Color(0.95f, 0.96f, 0.98f), 0.1f);
            const float d = 2.14f, w = 3.0f, h = 3.0f;
            Prim(PrimitiveType.Cube, "Back wall", root, new Vector3(0f, h / 2f, d + 0.05f), new Vector3(2f * w, h, 0.1f), wall, true);
            Prim(PrimitiveType.Cube, "Back wall band", root, new Vector3(0f, 0.45f, d - 0.002f), new Vector3(2f * w, 0.9f, 0.01f), band);
            Prim(PrimitiveType.Cube, "Left wall", root, new Vector3(-w - 0.05f, h / 2f, 0.4f), new Vector3(0.1f, h, 6f), wall, true);
            Prim(PrimitiveType.Cube, "Right wall", root, new Vector3(w + 0.05f, h / 2f, 0.4f), new Vector3(0.1f, h, 6f), wall, true);
            Prim(PrimitiveType.Cube, "Front wall", root, new Vector3(0f, h / 2f, -2.6f), new Vector3(2f * w, h, 0.1f), wall, true);
            Prim(PrimitiveType.Cube, "Ceiling", root, new Vector3(0f, h + 0.05f, 0.4f), new Vector3(2f * w, 0.1f, 6f), ceil, true);
        }

        static void BuildBench(Transform root)
        {
            var top = Lit("BenchTop", new Color(0.80f, 0.84f, 0.88f), 0.5f);
            var body = Lit("BenchBody", new Color(0.58f, 0.64f, 0.70f), 0.3f);
            // front edge z = 0.40, back edge z = 1.15; top surface at TopY
            var bench = Empty("Bench", root, Vector3.zero);
            var t = Prim(PrimitiveType.Cube, "Bench top", bench, new Vector3(0f, TopY - 0.03f, 0.875f), new Vector3(2.3f, 0.06f, 1.15f), top, true);
            Prim(PrimitiveType.Cube, "Bench body", bench, new Vector3(0f, (TopY - 0.06f) / 2f, 0.90f), new Vector3(2.2f, TopY - 0.06f, 1.08f), body, true);
        }

        // ------------------------------------------------------------------ tools
        static BenchDial BuildDial(Transform root, Vector3 pos)
        {
            var go = EmptyGo("Light dial", root, pos);
            Prim(PrimitiveType.Cylinder, "Plate", go.transform, new Vector3(0f, 0.005f, 0f), new Vector3(0.22f, 0.005f, 0.22f), Lit("DialPlate", new Color(0.82f, 0.85f, 0.88f), 0.4f));
            var face = Empty("Face", go.transform, new Vector3(0f, 0.07f, 0f));
            face.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            Prim(PrimitiveType.Cylinder, "Knob", face, Vector3.zero, new Vector3(0.13f, 0.02f, 0.13f), Lit("DialKnob", new Color(0.17f, 0.2f, 0.24f), 0.55f, 0.1f));
            var pivot = Empty("Pointer pivot", face, new Vector3(0f, 0.021f, 0f));
            Prim(PrimitiveType.Cube, "Pointer", pivot, new Vector3(0f, 0f, 0.03f), new Vector3(0.012f, 0.006f, 0.058f), Lit("DialPointer", Color.white, 0.4f));
            var blueMat = Lit("DialMarkerBlue", new Color(0.25f, 0.55f, 1f), 0.4f);
            var amberMat = Lit("DialMarkerAmber", new Color(1f, 0.82f, 0.25f), 0.4f);
            float a = 42f * Mathf.Deg2Rad;
            var blue = Prim(PrimitiveType.Sphere, "Blue marker", face, new Vector3(-Mathf.Sin(a) * 0.1f, 0.012f, Mathf.Cos(a) * 0.1f), Vector3.one * 0.03f, blueMat);
            var amber = Prim(PrimitiveType.Sphere, "Amber marker", face, new Vector3(Mathf.Sin(a) * 0.1f, 0.012f, Mathf.Cos(a) * 0.1f), Vector3.one * 0.03f, amberMat);
            var col = go.AddComponent<SphereCollider>(); col.center = new Vector3(0f, 0.09f, 0.02f); col.radius = 0.12f;
            go.AddComponent<XRSimpleInteractable>();
            var dial = go.AddComponent<BenchDial>();
            Ref(dial, "face", face); Ref(dial, "pointer", pivot);
            Ref(dial, "blueMarker", blue.GetComponent<Renderer>()); Ref(dial, "amberMarker", amber.GetComponent<Renderer>());
            return dial;
        }

        static BenchBell BuildBell(Transform root, Vector3 pos)
        {
            var go = EmptyGo("Tone bell", root, pos);
            Prim(PrimitiveType.Cylinder, "Base", go.transform, new Vector3(0f, 0.012f, 0f), new Vector3(0.16f, 0.012f, 0.16f), Lit("BellBase", new Color(0.38f, 0.26f, 0.16f), 0.3f));
            var ringMat = Lit("BellRing", new Color(0.38f, 0.26f, 0.16f), 0.3f);
            var ring = Prim(PrimitiveType.Cylinder, "Ring glow", go.transform, new Vector3(0f, 0.026f, 0f), new Vector3(0.19f, 0.003f, 0.19f), ringMat);
            var domeMat = Lit("BellDome", new Color(0.95f, 0.72f, 0.2f), 0.55f, 0.1f);
            var dome = Prim(PrimitiveType.Sphere, "Dome", go.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.13f, 0.09f, 0.13f), domeMat);
            Prim(PrimitiveType.Sphere, "Knob", dome.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.14f, 0.2f, 0.14f), domeMat);
            var cap = go.AddComponent<CapsuleCollider>(); cap.center = new Vector3(0f, 0.05f, 0f); cap.radius = 0.085f; cap.height = 0.12f;
            var trig = go.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.center = new Vector3(0f, 0.07f, 0f); trig.size = new Vector3(0.18f, 0.1f, 0.18f);
            var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;       // so fingertip triggers are reported
            go.AddComponent<XRSimpleInteractable>();
            var bell = go.AddComponent<BenchBell>();
            Ref(bell, "dome", dome.transform); Ref(bell, "domeRenderer", dome.GetComponent<Renderer>()); Ref(bell, "ringRenderer", ring.GetComponent<Renderer>());
            return bell;
        }

        static void BuildSlotAndCards(Transform root, Vector3 pos, out BenchSlot slot)
        {
            var go = EmptyGo("Prediction slot", root, pos);
            var holder = Prim(PrimitiveType.Cube, "Slot holder", go.transform, new Vector3(0f, 0.012f, 0f), new Vector3(0.18f, 0.024f, 0.07f), Lit("SlotDark", new Color(0.12f, 0.14f, 0.18f), 0.4f));
            var glowMat = Lit("SlotGlow", new Color(0.3f, 0.34f, 0.4f), 0.4f);
            var glow = Prim(PrimitiveType.Cube, "Slot groove", go.transform, new Vector3(0f, 0.026f, 0f), new Vector3(0.15f, 0.004f, 0.012f), glowMat);
            var sockGo = new GameObject("Socket"); sockGo.transform.SetParent(go.transform, false);
            sockGo.layer = 2;                       // "Ignore Raycast": the big catch area must not stop the simulator's aiming ray or the pointer ray
            sockGo.transform.localPosition = new Vector3(0f, 0.027f + 0.032f, 0f);
            var trig = sockGo.AddComponent<SphereCollider>(); trig.isTrigger = true; trig.radius = 0.15f;      // generous: a card released anywhere near is caught
            var socket = sockGo.AddComponent<XRSocketInteractor>();
            socket.showInteractableHoverMeshes = false;            // no red/blue ghost copy of the card

            var freeze = BuildCard(root, "Card Freeze", new Vector3(pos.x - 0.12f, TopY + 0.006f, pos.z - 0.12f), true);
            var noFreeze = BuildCard(root, "Card No freeze", new Vector3(pos.x + 0.02f, TopY + 0.006f, pos.z - 0.12f), false);
            slot = go.AddComponent<BenchSlot>();
            Ref(slot, "socket", socket); Ref(slot, "freezeCard", freeze); Ref(slot, "noFreezeCard", noFreeze); Ref(slot, "slotGlow", glow.GetComponent<Renderer>()); Ref(slot, "slotHolder", holder.GetComponent<Renderer>());
        }

        static BenchCard BuildCard(Transform root, string name, Vector3 pos, bool freeze)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = pos; go.transform.rotation = Quaternion.Euler(80f, 0f, 0f);
            Prim(PrimitiveType.Cube, "Card", go.transform, Vector3.zero, new Vector3(0.11f, 0.078f, 0.006f), Lit("CardWhite", Color.white, 0.4f));
            var box = go.AddComponent<BoxCollider>(); box.size = new Vector3(0.11f, 0.078f, 0.012f);
            var t = new GameObject("Text"); t.transform.SetParent(go.transform, false); t.transform.localPosition = new Vector3(0f, -0.016f, -0.0050f);
            var tm = t.AddComponent<TextMeshPro>();
            tm.text = freeze ? "Freeze" : "No freeze"; tm.fontSize = 0.3f; tm.enableAutoSizing = true; tm.fontSizeMin = 0.1f; tm.fontSizeMax = 0.4f; tm.textWrappingMode = TextWrappingModes.NoWrap; tm.fontStyle = FontStyles.Bold; tm.alignment = TextAlignmentOptions.Center;
            tm.color = new Color(0.11f, 0.14f, 0.2f); tm.rectTransform.sizeDelta = new Vector2(0.10f, 0.026f);
            var ic = new GameObject("Icon"); ic.transform.SetParent(go.transform, false); ic.transform.localPosition = new Vector3(0f, 0.016f, -0.0042f);
            var sr = ic.AddComponent<SpriteRenderer>(); sr.sprite = freeze ? BenchIcons.Freeze : BenchIcons.Dash; ic.transform.localScale = Vector3.one * 0.04f;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = 0.05f; rb.linearDamping = 0.5f; rb.angularDamping = 2f;
            var grab = go.AddComponent<XRGrabInteractable>();
            var card = go.AddComponent<BenchCard>(); card.freeze = freeze;
            return card;
        }

        static BenchChamber BuildChamber(Transform root, Vector3 pos, bool isControl)
        {
            var go = EmptyGo(isControl ? "Control chamber" : "Learned chamber", root, pos);
            // a chamber 0.30 x 0.20 x 0.24 m: dark frame on every edge, light blue glass tint, white floor
            const float W = 0.30f, H = 0.20f, D = 0.24f, T = 0.010f;
            var plate = Prim(PrimitiveType.Cube, "Under glow plate", go.transform, new Vector3(0f, 0.005f, 0f), new Vector3(W + 0.03f, 0.01f, D + 0.03f), Lit("ChamberPlate", new Color(0.78f, 0.84f, 0.9f), 0.4f));
            Prim(PrimitiveType.Cube, "Floor", go.transform, new Vector3(0f, 0.014f, 0f), new Vector3(W, 0.008f, D), Lit("ChamberFloor", new Color(0.97f, 0.97f, 0.95f), 0.3f));
            Prim(PrimitiveType.Cube, "Glass", go.transform, new Vector3(0f, 0.018f + H / 2f, 0f), new Vector3(W, H, D), Glass("ChamberGlass", new Color(0.62f, 0.8f, 0.95f, 0.30f)));
            var frameMat = Lit("ChamberFrame", new Color(0.16f, 0.19f, 0.24f), 0.5f, 0.2f);
            var rims = new List<Renderer>();
            float y0 = 0.018f, y1 = 0.018f + H;
            foreach (float y in new[] { y0, y1 })                          // the 8 horizontal edges (bottom and top)
            {
                foreach (float z in new[] { -D / 2f, D / 2f }) rims.Add(Prim(PrimitiveType.Cube, "Frame edge X", go.transform, new Vector3(0f, y, z), new Vector3(W + T, T, T), frameMat).GetComponent<Renderer>());
                foreach (float x in new[] { -W / 2f, W / 2f }) rims.Add(Prim(PrimitiveType.Cube, "Frame edge Z", go.transform, new Vector3(x, y, 0f), new Vector3(T, T, D + T), frameMat).GetComponent<Renderer>());
            }
            foreach (float x in new[] { -W / 2f, W / 2f })                  // the 4 vertical edges
                foreach (float z in new[] { -D / 2f, D / 2f }) rims.Add(Prim(PrimitiveType.Cube, "Frame edge Y", go.transform, new Vector3(x, y0 + H / 2f, z), new Vector3(T, H + T, T), frameMat).GetComponent<Renderer>());
            var col = go.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.018f + H / 2f, 0f); col.size = new Vector3(W + 0.01f, H + 0.01f, D + 0.01f);
            go.AddComponent<XRSimpleInteractable>();
            var ch = go.AddComponent<BenchChamber>();
            ch.isControl = isControl;
            ch.mouseRoot = Empty("Mouse root", go.transform, new Vector3(0f, 0.018f, 0f));
            ch.iconAnchor = Empty("Icon anchor", go.transform, new Vector3(0f, 0.27f, 0f));
            ch.rim = rims.ToArray();
            // a small "selected" label on the bench in front of the chamber; shown only while this chamber is the active one
            var label = new GameObject("Selected label");
            label.transform.SetParent(go.transform, false); label.transform.localPosition = new Vector3(0f, 0.018f, -0.30f);
            label.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);
            var lt = label.AddComponent<TextMeshPro>();
            lt.text = "SELECTED"; lt.fontSize = 0.22f; lt.alignment = TextAlignmentOptions.Center; lt.fontStyle = FontStyles.Bold;
            lt.color = new Color(0.1f, 0.4f, 0.85f); lt.rectTransform.sizeDelta = new Vector2(0.3f, 0.05f);
            ch.selectedLabel = label;
            Ref(ch, "frame", plate.GetComponent<Renderer>());
            EditorUtility.SetDirty(ch);
            return ch;
        }

        // ------------------------------------------------------------------ hologram
        static Transform BuildHologram(Transform root, Palette pal, out CircuitView circuit, out BenchMouseMonitor monitor, BenchChamber learned, BenchChamber control)
        {
            const float s = 0.23f;
            var board = new GameObject("Circuit Hologram").transform;
            board.SetParent(root, false);
            // the layout (with the two flow icons) is centred at about (-0.65, -0.3): move the origin so the centre sits at x = 0, y = 1.27, z = 1.30
            board.position = new Vector3(0.65f * s, 1.27f + 0.30f * s, 1.30f);
            board.localScale = Vector3.one * s;

            var disc = Prim(PrimitiveType.Cylinder, "Hologram disc", root, new Vector3(0f, TopY + 0.006f, 1.30f), new Vector3(0.95f, 0.004f, 0.95f),
                            UnlitTransparent("HologramDisc", new Color(0.35f, 0.8f, 0.78f, 0.16f)));

            var nodeMat = CopyOrganic("BenchNode", "CircuitNode", m => { m.SetColor("_BaseColor", new Color(0.12f, 0.66f, 0.62f)); m.SetColor("_RimColor", new Color(0.55f, 0.95f, 0.9f)); m.SetFloat("_RimIntensity", 0.5f); });
            var edgeMat = CopyOrganic("BenchEdge", "CircuitEdge", m => { m.SetColor("_BaseColor", new Color(0.12f, 0.6f, 0.58f)); m.SetColor("_RimColor", new Color(0.3f, 0.85f, 0.8f)); m.SetFloat("_RimIntensity", 0.6f); });

            var mon = new GameObject("Bench Mouse Monitor");
            mon.transform.SetParent(root, false);
            monitor = mon.AddComponent<BenchMouseMonitor>();
            Ref(monitor, "learnedChamber", learned); Ref(monitor, "controlChamber", control);
            Ref(monitor, "mousePrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Mouse.prefab"));
            Ref(monitor, "furMaterial", Lit("BenchMouseFur", new Color(0.96f, 0.94f, 0.9f), 0.25f));
            Ref(monitor, "pinkMaterial", Lit("BenchMousePink", new Color(1f, 0.72f, 0.76f), 0.3f));
            Ref(monitor, "eyeMaterial", Lit("BenchMouseEye", new Color(0.05f, 0.05f, 0.07f), 0.9f));

            circuit = board.gameObject.AddComponent<CircuitView>();
            Ref(circuit, "nodeMaterial", nodeMat); Ref(circuit, "edgeMaterial", edgeMat);
            Ref(circuit, "monitor", monitor); Ref(circuit, "palette", pal);
            Bool(circuit, "simpleNodes", true); Bool(circuit, "showOutputs", false); Bool(circuit, "benchLayout", true); Float(circuit, "blueGlowScale", 1.15f);

            // flow: the tone comes in on the left (an ear), the freezing goes out on the right (a snowflake). Layout only: the same graph as kg.json.
            AddFlowIcon(board, BenchIcons.Lucide("ear"), new Vector3(-2.95f, 0.40f, 0f), "tone in");
            AddFlowIcon(board, BenchIcons.Lucide("snowflake"), new Vector3(1.75f, 0.40f, 0f), "freezing out");
            Prim(PrimitiveType.Cube, "Flow in", board, new Vector3(-2.55f, 0.40f, 0.02f), new Vector3(0.36f, 0.03f, 0.03f), edgeMat);
            Prim(PrimitiveType.Cube, "Flow out", board, new Vector3(1.38f, 0.40f, 0.02f), new Vector3(0.36f, 0.03f, 0.03f), edgeMat);
            return board;
        }

        static void AddFlowIcon(Transform parent, Sprite sprite, Vector3 localPos, string label)
        {
            var go = new GameObject("Flow icon " + label);
            go.transform.SetParent(parent, false); go.transform.localPosition = localPos; go.transform.localScale = Vector3.one * 0.46f;
            var fsr = go.AddComponent<SpriteRenderer>(); fsr.sprite = sprite; fsr.color = label == "tone in" ? new Color(0.30f, 0.38f, 0.50f) : BenchIcons.FreezeBlue;
            var t = new GameObject("Flow label " + label);
            t.transform.SetParent(parent, false); t.transform.localPosition = localPos + new Vector3(0f, -0.46f, 0f);
            var tm = t.AddComponent<TextMeshPro>();
            tm.text = label; tm.fontSize = 2.4f; tm.alignment = TextAlignmentOptions.Center; tm.fontStyle = FontStyles.Bold;
            tm.color = new Color(0.06f, 0.10f, 0.21f); tm.rectTransform.sizeDelta = new Vector2(1.6f, 0.4f);
        }

        static Material CopyOrganic(string name, string source, System.Action<Material> tweak)
        {
            string path = MatDir + name + ".mat";
            System.IO.Directory.CreateDirectory(MatDir);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/" + source + ".mat");
                m = new Material(src) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            tweak(m);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
