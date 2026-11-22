using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// Positive ions (orange-red "+") around the channel. A few drift above the membrane (outside the cell) all the time;
    /// when the channel is open a stream of ions pours down through the pore and spreads out below (inside the cell).
    /// GPU-instanced view-aligned quads, so 200 ions cost almost nothing. Positions are in the patch's local space.
    /// </summary>
    public class IonStream : MonoBehaviour
    {
        [SerializeField] Material ionMaterial;
        [SerializeField] float topY = 1.15f;            // where the stream starts (above the pore)
        [SerializeField] float maxRate = 60f;           // ions per second at full current

        ParticleSystem stream, outside;

        void Awake()
        {
            var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            outside = Build("Ions outside the cell", quad);
            stream = Build("Ions entering the cell", quad);
            ConfigureOutside(outside);
            ConfigureStream(stream);
            outside.Play(); stream.Play();
        }

        /// <summary>0 = closed (no stream), 1 = full current.</summary>
        public void SetFlow(float flow)
        {
            if (stream == null) return;
            var em = stream.emission;
            em.rateOverTime = maxRate * Mathf.Clamp01(flow);
        }

        ParticleSystem Build(string name, Mesh quad)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Mesh;
            pr.mesh = quad;
            pr.alignment = ParticleSystemRenderSpace.View;
            pr.enableGPUInstancing = true;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            pr.sharedMaterial = ionMaterial;
            return ps;
        }

        void ConfigureOutside(ParticleSystem ps)
        {
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = 8f;
            main.startSpeed = 0.03f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.10f);
            var em = ps.emission; em.rateOverTime = 14f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.position = new Vector3(0f, 0.85f, 0f);
            sh.scale = new Vector3(2.3f, 0.7f, 2.3f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.18f; noise.frequency = 0.3f; noise.scrollSpeed = 0.1f;
            Fade(ps, 0.15f, 0.2f);
        }

        void ConfigureStream(ParticleSystem ps)
        {
            ps.transform.localPosition = new Vector3(0f, topY, 0f);
            ps.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);       // emitter forward = patch -Y: straight down the pore
            var main = ps.main;
            main.loop = true; main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = 2.0f;
            main.startSpeed = 1.2f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.10f);
            var em = ps.emission; em.rateOverTime = 0f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 0f; sh.radius = 0.13f; sh.radiusThickness = 1f;
            // after the pore (about 55% of the life) the ions spread out sideways inside the cell
            var vol = ps.velocityOverLifetime; vol.enabled = true;
            vol.space = ParticleSystemSimulationSpace.Local;
            vol.x = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 0f));
            vol.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 0f));
            vol.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 0f));
            vol.radial = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.55f, 0f), new Keyframe(1f, 0.6f)));
            Fade(ps, 0.08f, 0.35f);
        }

        static void Fade(ParticleSystem ps, float fadeIn, float fadeOut)
        {
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(1f, 1f - fadeOut), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }
    }
}
