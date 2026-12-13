using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

namespace LightSwitch
{
    [DefaultExecutionOrder(20000)]
    public sealed class BenchRayVisibility : MonoBehaviour
    {
        public LightWand wand;
        public Renderer wandBeam;
        NearFarInteractor[] rays;
        CurveVisualController[] curves;
        void Start(){rays=FindObjectsByType<NearFarInteractor>(FindObjectsSortMode.None);curves=FindObjectsByType<CurveVisualController>(FindObjectsSortMode.None);Application.onBeforeRender+=Filter;}
        void LateUpdate(){Filter();}
        [BeforeRenderOrder(20000)]
        void Filter()
        {
            if(rays!=null)foreach(var ray in rays)
            {
                if(ray==null)continue;
                bool usable=ray.isActiveAndEnabled && (ray.hasHover || ray.hasSelection);
                if(!usable && ray.TryGetUIModel(out var ui) && ui.currentRaycast.isValid)
                {
                    var hit=ui.currentRaycast.gameObject;
                    usable=hit!=null && (hit.GetComponentInParent<Selectable>()!=null || hit.GetComponentInParent<IPointerClickHandler>()!=null);
                }
                foreach(var line in ray.GetComponentsInChildren<LineRenderer>(true))line.enabled=usable;
                if(curves!=null)foreach(var visual in curves)
                    if(visual!=null && ReferenceEquals(visual.curveInteractionDataProvider,ray) && visual.lineRenderer!=null)
                    {
                        visual.maxVisualCurveDistance=3f;visual.restingVisualLineLength=0f;visual.extendLineToEmptyHit=false;
                        visual.lineRenderer.enabled=usable;visual.lineRenderer.widthMultiplier=0.2f;
                    }
            }
            if(wand!=null && wandBeam!=null)wandBeam.enabled=wand.IsLightOn && wand.Target!=null;
        }
        void OnDestroy(){Application.onBeforeRender-=Filter;}
    }
}
