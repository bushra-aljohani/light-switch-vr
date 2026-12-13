using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightSwitch
{
    [DefaultExecutionOrder(-500)]
    public sealed class BenchPresentation : MonoBehaviour
    {
        public BenchPresentationSettings settings;
        RenderPipelineAsset previousPipeline;
        bool changedPipeline;

        void Awake()
        {
            if (settings == null) return;
            previousPipeline = QualitySettings.renderPipeline;
            if (settings.pcPipeline != null)
            {
                QualitySettings.renderPipeline = settings.pcPipeline;
                changedPipeline = true;
            }
            ApplySurfaces();
        }

        public void ApplySurfaces()
        {
            if (settings == null) return;
            foreach (var renderer in GetSceneRenderers())
            {
                if (!(renderer is MeshRenderer) || renderer.GetComponent<TMPro.TMP_SubMesh>() != null || renderer.GetComponent<TMPro.TMP_Text>() != null) continue;
                var original = renderer.sharedMaterial;
                if (original == null) continue;
                string name = original.name.Replace(" (Instance)", "");
                Material replacement = null;
                if (name == "BenchTop") replacement = settings.benchTop;
                else if (name == "RoomFloor") replacement = settings.floor;
                else if (name == "RoomWall" || name == "RoomCeiling") replacement = settings.wall;
                else if (name == "ChamberGlass") replacement = settings.glass;
                else if (name == "BellDome") replacement = settings.brass;
                else if (name == "DialKnob" || name == "DialBase" || name == "Slot") replacement = settings.rubber;
                else if (name == "DialPlate" || name == "BellBase" || name == "WandStand" || name == "ChamberFrame") replacement = settings.metal;
                if (replacement != null) renderer.sharedMaterial = replacement;
                bool opaque = renderer.sharedMaterial.renderQueue < 3000;
                bool physical = renderer.transform.root.name != "Kimi room props" && renderer.GetComponentInParent<GroupNode>() == null && !renderer.name.Contains("Flow") && !renderer.name.Contains("Label") && !renderer.name.ToLowerInvariant().Contains("wall") && renderer.name != "Ceiling" && !renderer.name.Contains("Teleport");
                if (opaque && physical)
                {
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                }
                renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            }
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var text in root.GetComponentsInChildren<TMPro.TMP_Text>(true))
                    if (text.name.StartsWith("Caption ")) text.color = new Color(0.97f,0.96f,0.91f);
        }

        IEnumerable<Renderer> GetSceneRenderers()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) yield return renderer;
        }

        IEnumerator Start()
        {
            yield return null; // The existing controller has now built the mice and circuit.
            foreach (var mouse in FindObjectsByType<BenchMouseActor>(FindObjectsSortMode.None))
            {
                var eyes = new List<Renderer>();
                foreach (var renderer in mouse.GetComponentsInChildren<MeshRenderer>())
                {
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (renderer.name.Contains("Eye") && filter != null && filter.sharedMesh != null && filter.sharedMesh.isReadable) eyes.Add(renderer);
                }
                // Only the two unanimated eyes are combined. Fur/feet/ears/tail keep all existing pose/tint bindings.
                if (eyes.Count > 1) BenchBatching.Merge(mouse.transform, eyes, "Mouse eyes");
            }
            var circuit = FindAnyObjectByType<CircuitView>();
            if (circuit != null && circuit.GetComponent<BenchCircuitAccents>() == null)
                circuit.gameObject.AddComponent<BenchCircuitAccents>();
        }

        void OnDestroy()
        {
            if (changedPipeline) QualitySettings.renderPipeline = previousPipeline;
        }
    }
}
