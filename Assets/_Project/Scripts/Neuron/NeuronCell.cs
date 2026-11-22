using System;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// The glowing neuron. Keeps a list of live spikes and sends them to the Organic shader, which draws each
    /// spike travelling along the fibre using the mesh's UV "u" (0 at the soma, 1 at the far tips).
    /// Light only carries meaning here: the soma glows while light hits it and flashes when a spike fires.
    /// Simplified educational model.
    /// </summary>
    public class NeuronCell : MonoBehaviour, ILightTarget
    {
        const int MaxSpikes = 32;   // must match LS_MAX_SPIKES in Organic.shader

        [Header("Parts (set by the prefab)")]
        [SerializeField] Renderer somaRenderer;
        [SerializeField] Renderer dendriteRenderer;
        [SerializeField] Renderer nucleusRenderer;
        [SerializeField] Renderer spinesRenderer;
        [SerializeField] Transform somaPoint;

        [Header("Spike")]
        [Tooltip("Speed of a spike in u per second. Keep equal to Spike Speed on the NeuronAxon material.")]
        [SerializeField] float spikeSpeed = 1.6f;
        [SerializeField] float spikeLifetime = 0.9f;

        static readonly int SpikesId = Shader.PropertyToID("_LS_SpikeAges");
        static readonly int SpikeCountId = Shader.PropertyToID("_LS_SpikeCount");
        static readonly int ActiveId = Shader.PropertyToID("_Active");

        readonly float[] ages = new float[MaxSpikes];
        int count;
        float flash;            // 0..1, jumps to 1 on a spike, fades quickly
        float lightLevel;       // 0..1, follows whether light is hitting the neuron
        bool illuminated;
        MaterialPropertyBlock block;

        /// <summary>Raised every time a spike is fired.</summary>
        public event Action Fired;

        public int SpikeTotal { get; private set; }
        public bool IsIlluminated => illuminated;
        public Vector3 SomaPosition => somaPoint != null ? somaPoint.position : transform.position;

        void Awake()
        {
            block = new MaterialPropertyBlock();
        }

        void OnDisable()
        {
            Shader.SetGlobalFloat(SpikeCountId, 0f);
            count = 0;
        }

        /// <summary>Reset the spike counter and clear spikes that are still travelling.</summary>
        public void ResetCounter()
        {
            SpikeTotal = 0;
            count = 0;
            flash = 0f;
        }

        /// <summary>Tell the neuron whether blue light is currently hitting it (the wand calls this).</summary>
        public void SetIlluminated(bool value) => illuminated = value;

        /// <summary>Fire one spike: it starts at the soma and runs along the axon.</summary>
        public void Fire()
        {
            if (count >= MaxSpikes)     // drop the oldest if the list is full
            {
                Array.Copy(ages, 1, ages, 0, MaxSpikes - 1);
                count = MaxSpikes - 1;
            }
            ages[count++] = 0f;
            flash = 1f;
            SpikeTotal++;
            Fired?.Invoke();
        }

        void Update()
        {
            float dt = Time.deltaTime;

            // age the spikes, drop the expired ones (oldest are first)
            int keepFrom = 0;
            for (int i = 0; i < count; i++)
            {
                ages[i] += dt;
                if (ages[i] > spikeLifetime) keepFrom = i + 1;
            }
            if (keepFrom > 0)
            {
                Array.Copy(ages, keepFrom, ages, 0, count - keepFrom);
                count -= keepFrom;
            }
            Shader.SetGlobalFloatArray(SpikesId, ages);
            Shader.SetGlobalFloat(SpikeCountId, count);

            // soma glow: light on the cell raises it, a spike flashes it
            lightLevel = Mathf.MoveTowards(lightLevel, illuminated ? 1f : 0f, dt * 6f);
            flash = Mathf.MoveTowards(flash, 0f, dt * 5f);
            Apply(somaRenderer, Mathf.Clamp01(lightLevel * 0.55f + flash * 0.75f));
            Apply(dendriteRenderer, Mathf.Clamp01(lightLevel * 0.35f));
            Apply(spinesRenderer, Mathf.Clamp01(lightLevel * 0.35f));
            Apply(nucleusRenderer, Mathf.Clamp01(lightLevel * 0.25f + flash * 0.9f));
        }

        void Apply(Renderer r, float active)
        {
            if (r == null) return;
            r.GetPropertyBlock(block);
            block.SetFloat(ActiveId, active);
            r.SetPropertyBlock(block);
        }
    }
}
