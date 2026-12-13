#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightSwitch
{
    /// <summary>
    /// Desktop only (XR Interaction Simulator): the simulated hands.
    ///  - the controller models are shown small and see-through at all times, so the player sees where the hand is without the model hiding the bench;
    ///    F3 (or key 8) switches them off completely
    ///  - the hands cannot go through the bench, the chambers or the walls (BenchHandGuard)
    ///  - the pointer ray is only drawn while it points at something that can be used (an object, a button)
    /// In a headset none of this runs.
    /// </summary>
    public class BenchHands : MonoBehaviour
    {
        public bool Visible = true;
        float nextTick;
        readonly HashSet<Renderer> done = new HashSet<Renderer>();
        readonly HashSet<GameObject> guarded = new HashSet<GameObject>(), scaled = new HashSet<GameObject>();
        NearFarInteractor[] rays = new NearFarInteractor[0];
        Material ghost;
        DemoMode demo;

        Material Ghost()
        {
            if (ghost != null) return ghost;
            ghost = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Bench hand ghost (runtime)" };
            ghost.SetColor("_BaseColor", new Color(0.78f, 0.86f, 1f, 0.30f));
            ghost.SetFloat("_Surface", 1f); ghost.SetFloat("_Blend", 0f);
            ghost.SetOverrideTag("RenderType", "Transparent");
            ghost.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            ghost.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            ghost.SetInt("_ZWrite", 0);
            ghost.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            ghost.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 20;
            return ghost;
        }

        void Update()
        {
            var xr=FindAnyObjectByType<BenchQuestLinkSupport>();
            if ((xr!=null && xr.HeadsetActive) || UnityEngine.XR.XRSettings.isDeviceActive || Time.time < nextTick) return;
            nextTick = Time.time + 0.2f;
            if (demo == null) demo = FindFirstObjectByType<DemoMode>();
            foreach (var n in new[] { "Left Controller", "Right Controller" })
            {
                var go = GameObject.Find(n);
                if (go != null && guarded.Add(go) && go.GetComponent<BenchHandGuard>() == null) go.AddComponent<BenchHandGuard>();
            }
            foreach (var n in new[] { "Left Controller Visual", "Right Controller Visual" })
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                if (scaled.Add(go)) go.transform.localScale *= 0.6f;           // small: the player sees where the hand is without it covering the bench
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is LineRenderer) continue;
                    if (done.Add(r))
                    {
                        var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                        for (int i = 0; i < mats.Length; i++) mats[i] = Ghost();
                        r.sharedMaterials = mats;
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                    }
                    bool hiddenByDemo = demo != null && demo.ControllersHidden;       // the story and the recording hide the hands: not shown again here
                    if (!hiddenByDemo && r.enabled != Visible) r.enabled = Visible;
                }
            }
            if (rays.Length == 0 || rays[0] == null) rays = FindObjectsByType<NearFarInteractor>(FindObjectsSortMode.None);
        }

        void LateUpdate()
        {
            if (UnityEngine.XR.XRSettings.isDeviceActive) return;
            if (demo != null && demo.ControllersHidden) return;           // the story and the recording hide the rays too
            foreach (var ray in rays)
            {
                if (ray == null) continue;
                bool pointing = ray.hasHover || ray.hasSelection;
                if (!pointing && ray.TryGetUIModel(out var model)) pointing = model.currentRaycast.isValid;
                foreach (var lr in ray.GetComponentsInChildren<LineRenderer>(true))
                    if (lr.gameObject.activeSelf != pointing) lr.gameObject.SetActive(pointing);
            }
        }
    }
}
#else
namespace LightSwitch { public class BenchHands : UnityEngine.MonoBehaviour { public bool Visible = true; } }
#endif
