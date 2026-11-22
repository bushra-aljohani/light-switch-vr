using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LightSwitch.EditorTools
{
    /// <summary>Repeatable scene builders. Each starts from a copy of the Foundation scene (environment, rig, managers).</summary>
    public static class SceneBuilders
    {
        const string ScenesDir = "Assets/_Project/Scenes/";
        const string Prefabs = "Assets/_Project/Prefabs/";

        static Palette Pal => AssetDatabase.LoadAssetAtPath<Palette>("Assets/_Project/Data/Palette.asset");

        static GameObject Place(string prefabName, Vector3 pos, Vector3 euler, float scale, Scene scene)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefabName + ".prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        static Scene StartFromFoundation(string newSceneName)
        {
            // Unloading a scene with world-space panels in Edit mode makes XRI log harmless KeyNotFoundExceptions; switch the raycasters off first.
            foreach (var rc in Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>(FindObjectsInactive.Include)) rc.enabled = false;
            var fnd = EditorSceneManager.OpenScene(ScenesDir + "Foundation.unity", OpenSceneMode.Single);
            EditorSceneManager.SaveScene(fnd, ScenesDir + newSceneName + ".unity", false);   // active scene becomes the copy
            var scene = SceneManager.GetActiveScene();
            var old = Object.FindAnyObjectByType<InfoPanel>();
            if (old != null) Object.DestroyImmediate(old.gameObject);
            AssetFactory.ApplyLook(scene);
            return scene;
        }

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[Light Switch] {field} not found on {target.GetType().Name}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }

        // ------------------------------------------------------------------ ModelPreview
        [MenuItem("Tools/Light Switch/Build/Model Preview Scene")]
        public static void BuildModelPreview()
        {
            var scene = StartFromFoundation("ModelPreview");
            Place("Mouse", new Vector3(-0.1f, 0f, 3.0f), new Vector3(0, 200, 0), 1.0f, scene);
            Place("ChannelPatch", new Vector3(-0.9f, 1.15f, 3.0f), new Vector3(-50, 0, 0), 0.5f, scene);
            Place("Algae", new Vector3(1.4f, 1.4f, 3.2f), new Vector3(0, 200, 0), 0.9f, scene);
            Place("Neuron", new Vector3(1.6f, 3.0f, 9.0f), Vector3.zero, 0.4f, scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Light Switch] ModelPreview rebuilt.");
        }

        // ------------------------------------------------------------------ Neuron (Deisseroth 2005)
        [MenuItem("Tools/Light Switch/Build/Neuron Scene")]
        public static void BuildNeuronScene()
        {
            var pal = Pal;
            var scene = StartFromFoundation("Neuron");

            var neuronGo = Place("Neuron", new Vector3(1.7f, 2.3f, 4.0f), new Vector3(0, 0, -18), 0.38f, scene);
            var wandGo = Place("LightWand", new Vector3(0.5f, 1.15f, 0.85f), Vector3.zero, 1f, scene);
            var dialGo = Place("PulseDial", new Vector3(0.12f, 0.95f, 0.85f), new Vector3(-50, 0, 0), 0.75f, scene);

            // ----- instruction panel: text, then a row of four rate buttons
            var info = Place("InfoPanel", new Vector3(-1.5f, 1.35f, 2.5f), new Vector3(0, -33, 0), 0.001f, scene);
            info.name = "Instructions Panel";
            var infoPanel = info.GetComponent<InfoPanel>();
            infoPanel.SetContent("Neuron  |  Deisseroth 2005",
                "<b>1</b>  Grab the wand (grip).\n" +
                "<b>2</b>  Hold the trigger and aim the blue light at the neuron.\n" +
                "<b>3</b>  Turn the dial, or press a rate below.\n" +
                "A pulse that hits the neuron = one spike.");
            infoPanel.SetFooter("Neuron shape: NeuroMorpho.Org NMO_113909 (RRID:SCR_002145), simplified model");
            infoPanel.Footer.fontSize = 22;
            var buttonRow = infoPanel.AddRow(110f, "Rate Buttons");
            var hl = buttonRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 18f; hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            var dial = dialGo.GetComponent<PulseRateDial>();
            int[] rates = { 5, 10, 20, 30 };
            for (int i = 0; i < rates.Length; i++)
            {
                var btn = NewButton(buttonRow, $"Rate {rates[i]}", $"{rates[i]} /s", pal);
                UnityEventTools.AddIntPersistentListener(btn.onClick, dial.SetIndex, i);
            }

            // ----- live trace panel: status text, then the plot
            var tr = Place("InfoPanel", new Vector3(0.15f, 1.0f, 2.7f), new Vector3(0, 6, 0), 0.0012f, scene);
            tr.name = "Trace Panel";
            var trPanel = tr.GetComponent<InfoPanel>();
            trPanel.SetContent("Live trace", "");
            var plotRow = trPanel.AddRow(330f, "Plot");
            var img = new GameObject("Trace Image", typeof(RectTransform), typeof(RawImage));
            img.transform.SetParent(plotRow, false);
            var irt = (RectTransform)img.transform;
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one; irt.offsetMin = irt.offsetMax = Vector2.zero;
            img.GetComponent<RawImage>().raycastTarget = false;
            AddLabel(plotRow, "Blue light pulses", pal, new Vector2(0.01f, 0.80f), new Vector2(0.6f, 1f), pal.blueLight);
            AddLabel(plotRow, "Membrane voltage (stylised)", pal, new Vector2(0.01f, 0.52f), new Vector2(0.7f, 0.72f), pal.cyan);
            var trace = tr.AddComponent<NeuronTrace>();
            SetRef(trace, "target", img.GetComponent<RawImage>());
            SetRef(trace, "palette", pal);

            // ----- experiment controller
            var exp = new GameObject("Neuron Experiment").AddComponent<NeuronExperiment>();
            SetRef(exp, "neuron", neuronGo.GetComponent<NeuronCell>());
            SetRef(exp, "wand", wandGo.GetComponent<LightWand>());
            SetRef(exp, "dial", dial);
            SetRef(exp, "trace", trace);
            SetRef(exp, "statusText", trPanel.Body);

            // Demo Mode (Editor / desktop only): SPACE light, 1-4 rate, R reset, P 60 s autoplay
            var demo = exp.gameObject.AddComponent<NeuronDemoMode>();
            SetRef(demo, "wand", wandGo.GetComponent<LightWand>());
            SetRef(demo, "neuron", neuronGo.GetComponent<NeuronCell>());
            SetRef(demo, "dial", dial);
            SetRef(demo, "experiment", exp);
            var rig = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            SetRef(demo, "cameraRig", rig != null ? rig.transform : null);

            EditorSceneManager.SaveScene(scene);

            string path = ScenesDir + "Neuron.unity";
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == path)) list.Insert(1, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[Light Switch] Neuron scene built.");
        }

        // ------------------------------------------------------------------ Causal Lab
        [MenuItem("Tools/Light Switch/Build/Causal Lab Scene")]
        public static void BuildCausalLab()
        {
            var pal = Pal;
            var scene = StartFromFoundation("CausalLab");

            var root = new GameObject("Causal Lab");
            var board = new GameObject("Circuit Board").transform;
            board.SetParent(root.transform, false);
            board.position = new Vector3(-0.5f, 2.1f, 3.6f);
            board.localScale = Vector3.one * 0.65f;

            var monitor = board.gameObject.AddComponent<MouseMonitor>();
            SetRef(monitor, "mousePrefab", AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Mouse.prefab"));
            SetRef(monitor, "glassMaterial", AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/MonitorGlass.mat"));
            SetRef(monitor, "floorMaterial", AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/MonitorFloor.mat"));

            var circuit = board.gameObject.AddComponent<CircuitView>();
            SetRef(circuit, "nodeMaterial", AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/CircuitNode.mat"));
            SetRef(circuit, "edgeMaterial", AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/CircuitEdge.mat"));
            SetRef(circuit, "monitor", monitor);
            SetRef(circuit, "palette", pal);

            // caption on the board: this is a teaching model
            var cap = new GameObject("Teaching Model Caption");
            cap.transform.SetParent(board, false);
            cap.transform.localPosition = new Vector3(0.65f, 1.5f, 0f);
            var capText = cap.AddComponent<TextMeshPro>();
            capText.text = "This circuit is a simplified teaching model, inspired by real research; it is not a map of a real brain.";
            capText.fontSize = 0.7f; capText.fontStyle = FontStyles.Italic; capText.alignment = TextAlignmentOptions.Center;
            capText.color = pal.textMuted; capText.rectTransform.sizeDelta = new Vector2(5.5f, 0.3f);

            var lab = root.AddComponent<CausalLabController>();
            SetRef(lab, "kgJson", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/kg.json"));
            SetRef(lab, "presetsJson", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/qa_presets.json"));
            SetRef(lab, "palette", pal);
            SetRef(lab, "circuit", circuit);

            var demo = root.AddComponent<CausalLabDemoMode>();
            SetRef(demo, "lab", lab);
            var rig = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            SetRef(demo, "cameraRig", rig != null ? rig.transform : null);

            EditorSceneManager.SaveScene(scene);
            string path = ScenesDir + "CausalLab.unity";
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == path)) list.Insert(2, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[Light Switch] Causal Lab scene built.");
        }

        // ------------------------------------------------------------------ Gate (Nagel 2003)
        static Material IonMaterial(Palette pal)
        {
            const string path = "Assets/_Project/Art/Materials/Ion.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                AssetDatabase.CopyAsset("Assets/_Project/Art/Materials/Dust.mat", path);     // same soft additive particle shader
                m = AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            var c = Palette.Glow(pal.ion, 1.15f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            EditorUtility.SetDirty(m);
            return m;
        }

        [MenuItem("Tools/Light Switch/Build/Gate Scene")]
        public static void BuildGateScene()
        {
            if (Application.isPlaying) { Debug.LogError("[Light Switch] Stop Play mode before building."); return; }
            var pal = Pal;
            var scene = StartFromFoundation("Gate");

            var patchGo = Place("ChannelPatch", new Vector3(1.0f, 2.2f, 4.6f), new Vector3(-28, 0, 0), 0.7f, scene);
            patchGo.name = "Membrane Patch";
            var wandGo = Place("LightWand", new Vector3(0.5f, 1.15f, 0.85f), Vector3.zero, 1f, scene);

            // light target: a box around the channel (the membrane itself does not block the beam)
            var channelT = patchGo.transform.Find("Channel");
            var rends = channelT.GetComponentsInChildren<Renderer>();
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            var targetGo = new GameObject("Light Target");
            targetGo.transform.SetParent(patchGo.transform, false);
            var box = targetGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = patchGo.transform.InverseTransformPoint(b.center);
            box.size = patchGo.transform.InverseTransformVector(b.size);
            box.size = new Vector3(Mathf.Abs(box.size.x) * 1.5f + 0.2f, Mathf.Abs(box.size.y) * 1.2f + 0.2f, Mathf.Abs(box.size.z) * 1.5f + 0.2f);

            var ionsGo = new GameObject("Ions");
            ionsGo.transform.SetParent(patchGo.transform, false);
            var ions = ionsGo.AddComponent<IonStream>();
            SetRef(ions, "ionMaterial", IonMaterial(pal));

            var channel = patchGo.AddComponent<GateChannel>();
            SetRef(channel, "halfPosX", channelT.Find("Channel_Half_PosX"));
            SetRef(channel, "halfNegX", channelT.Find("Channel_Half_NegX"));
            SetRef(channel, "ions", ions);
            var so = new SerializedObject(channel);
            var arr = so.FindProperty("halfRenderers");
            var halves = new System.Collections.Generic.List<Renderer>();
            foreach (var r in channelT.GetComponentsInChildren<Renderer>()) halves.Add(r);
            arr.arraySize = halves.Count;
            for (int i = 0; i < halves.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = halves[i];
            so.ApplyModifiedProperties();

            // ----- instruction panel
            var info = Place("InfoPanel", new Vector3(-1.5f, 1.35f, 2.5f), new Vector3(0, -33, 0), 0.001f, scene);
            info.name = "Instructions Panel";
            var infoPanel = info.GetComponent<InfoPanel>();
            infoPanel.SetContent("Gate  |  Nagel 2003",
                "<b>1</b>  Grab the wand (grip).\n" +
                "<b>2</b>  Hold the trigger and aim the blue light at the channel.\n" +
                "<b>3</b>  Light on: the gate opens, positive ions (+) flow in.\n" +
                "<b>4</b>  Light off: the gate closes.");
            infoPanel.SetFooter("Channelrhodopsin-2 (Nagel et al. 2003), simplified educational model");
            infoPanel.Footer.fontSize = 22;

            // ----- trace panel
            var tr = Place("InfoPanel", new Vector3(0.15f, 0.95f, 2.7f), new Vector3(0, 6, 0), 0.0012f, scene);
            tr.name = "Trace Panel";
            var trPanel = tr.GetComponent<InfoPanel>();
            trPanel.SetContent("Live current", "");
            var plotRow = trPanel.AddRow(330f, "Plot");
            var img = new GameObject("Trace Image", typeof(RectTransform), typeof(RawImage));
            img.transform.SetParent(plotRow, false);
            var irt = (RectTransform)img.transform;
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one; irt.offsetMin = irt.offsetMax = Vector2.zero;
            img.GetComponent<RawImage>().raycastTarget = false;
            AddLabel(plotRow, "Blue light", pal, new Vector2(0.01f, 0.84f), new Vector2(0.6f, 1f), pal.textPrimary);
            AddLabel(plotRow, "Inward current of + ions (arbitrary units)", pal, new Vector2(0.01f, 0.02f), new Vector2(0.95f, 0.2f), pal.ion);
            var trace = tr.AddComponent<GateTrace>();
            SetRef(trace, "target", img.GetComponent<RawImage>());
            SetRef(trace, "palette", pal);
            SetRef(trace, "channel", channel);

            // ----- experiment + Demo Mode
            var exp = new GameObject("Gate Experiment").AddComponent<GateExperiment>();
            SetRef(exp, "channel", channel);
            SetRef(exp, "wand", wandGo.GetComponent<LightWand>());
            SetRef(exp, "trace", trace);
            SetRef(exp, "statusText", trPanel.Body);
            var demo = exp.gameObject.AddComponent<GateDemoMode>();
            SetRef(demo, "wand", wandGo.GetComponent<LightWand>());
            SetRef(demo, "channel", channel);
            SetRef(demo, "experiment", exp);
            var rig = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            SetRef(demo, "cameraRig", rig != null ? rig.transform : null);

            EditorSceneManager.SaveScene(scene);
            string path = ScenesDir + "Gate.unity";
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == path)) list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[Light Switch] Gate scene built.");
        }

        // ------------------------------------------------------------------ small UI helpers
        static Button NewButton(RectTransform parent, string name, string text, Palette pal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.08f, 0.2f, 0.32f, 1f);
            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.5f, 0.9f, 1f); colors.pressedColor = new Color(0.3f, 0.6f, 0.9f);
            btn.colors = colors;
            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(go.transform, false);
            var lrt = (RectTransform)label.transform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            var t = label.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = 40; t.fontStyle = FontStyles.Bold; t.alignment = TextAlignmentOptions.Center; t.color = pal.textPrimary;
            t.raycastTarget = false;
            return btn;
        }

        static void AddLabel(RectTransform parent, string text, Palette pal, Vector2 aMin, Vector2 aMax, Color color)
        {
            var go = new GameObject("Label " + text, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = 28; t.alignment = TextAlignmentOptions.TopLeft; t.color = color; t.raycastTarget = false;
        }
    }
}
