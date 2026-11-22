using TMPro;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// Scene "Gate" (Nagel 2003): connects the wand, the channel, the sound, the vibration and the current trace.
    /// Light on the channel: it opens (clunk, buzz), ions stream in (soft ticks, light buzz), the current trace drops.
    /// Light off or aimed away: it closes (clunk). Simplified educational model.
    /// </summary>
    public class GateExperiment : MonoBehaviour
    {
        [SerializeField] GateChannel channel;
        [SerializeField] LightWand wand;
        [SerializeField] GateTrace trace;
        [SerializeField] TMP_Text statusText;

        AudioClip clunk, tick;
        int openings;
        float openSeconds, tickTimer, buzzTimer;

        public int Openings => openings;
        public float OpenSeconds => openSeconds;

        void Awake()
        {
            clunk = ProceduralAudio.Clunk();
            tick = ProceduralAudio.IonTick();
        }

        void OnEnable()
        {
            if (channel != null) { channel.Opened += OnOpened; channel.Closed += OnClosed; }
        }

        void OnDisable()
        {
            if (channel != null) { channel.Opened -= OnOpened; channel.Closed -= OnClosed; }
        }

        public void ResetCounters()
        {
            openings = 0; openSeconds = 0f;
            if (channel != null) channel.ResetInstantly();
            if (trace != null) trace.Clear();
            Refresh();
        }

        void OnOpened()
        {
            openings++;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayAt(clunk, channel.CentrePosition, 0.9f, 1.0f);
            if (wand != null) wand.Buzz(0.6f, 0.12f);
        }

        void OnClosed()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayAt(clunk, channel.CentrePosition, 0.6f, 0.75f);
            if (wand != null) wand.Buzz(0.3f, 0.08f);
        }

        void Update()
        {
            if (channel == null) return;
            float cur = channel.Current;
            if (channel.IsOpen) openSeconds += Time.deltaTime;

            // soft ticks: more ions, more ticks
            if (cur > 0.05f && AudioManager.Instance != null)
            {
                tickTimer -= Time.deltaTime;
                if (tickTimer <= 0f)
                {
                    tickTimer = Mathf.Lerp(0.22f, 0.07f, cur) * Random.Range(0.7f, 1.3f);
                    AudioManager.Instance.PlayAt(tick, channel.CentrePosition, 0.35f, Random.Range(0.85f, 1.3f));
                }
                // faint continuous vibration while ions flow
                buzzTimer -= Time.deltaTime;
                if (buzzTimer <= 0f && wand != null) { buzzTimer = 0.1f; wand.Buzz(0.08f + 0.12f * cur, 0.1f); }
            }
            Refresh();
        }

        void Refresh()
        {
            if (statusText == null || channel == null) return;
            string state = channel.IsOpen ? "<color=#7FE0FF><b>OPEN</b></color>  (positive ions flow in)" : (channel.OpenFraction > 0.05f ? "closing..." : "closed");
            string light = wand != null && wand.IsLightOn ? (channel.IsLit ? "ON, on the channel" : "ON, missing the channel") : "off";
            statusText.text =
                $"Light: {light}\nChannel: {state}\n" +
                $"Times opened: <b>{openings}</b>   Open for: {openSeconds:0.0} s";
        }
    }
}
