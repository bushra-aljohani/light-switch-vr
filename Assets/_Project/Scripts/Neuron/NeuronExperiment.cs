using TMPro;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// Scene "Neuron" (Deisseroth 2005): connects the wand, the dial, the neuron, the sound, the vibration and the trace.
    /// A light pulse that hits the neuron makes one spike: wave along the axon, a crackle from the neuron,
    /// a buzz in the controller holding the wand, and a mark on the trace. A pulse that misses does nothing.
    /// </summary>
    public class NeuronExperiment : MonoBehaviour
    {
        [SerializeField] NeuronCell neuron;
        [SerializeField] LightWand wand;
        [SerializeField] PulseRateDial dial;
        [SerializeField] NeuronTrace trace;
        [SerializeField] TMP_Text statusText;

        AudioClip crackle;
        int pulsesTotal, missed;

        public int PulsesTotal => pulsesTotal;
        public int MissedPulses => missed;

        void Awake()
        {
            crackle = ProceduralAudio.Crackle();
        }

        void OnEnable()
        {
            if (wand != null) wand.Pulse += OnPulse;
            if (dial != null) dial.RateChanged += OnRateChanged;
        }

        void OnDisable()
        {
            if (wand != null) wand.Pulse -= OnPulse;
            if (dial != null) dial.RateChanged -= OnRateChanged;
        }

        void Start()
        {
            if (dial != null && wand != null) wand.pulsesPerSecond = dial.Rate;
            RefreshStatus();
        }

        /// <summary>Set the pulse, miss and spike counters back to zero and clear the trace.</summary>
        public void ResetCounters()
        {
            pulsesTotal = 0;
            missed = 0;
            if (neuron != null) neuron.ResetCounter();
            if (trace != null) trace.Clear();
            RefreshStatus();
        }

        void OnRateChanged(int rate)
        {
            if (wand != null) wand.pulsesPerSecond = rate;
            RefreshStatus();
        }

        void OnPulse(bool hitNeuron)
        {
            pulsesTotal++;
            if (trace != null) trace.RecordLightPulse();
            if (!hitNeuron) { missed++; RefreshStatus(); return; }

            neuron.Fire();
            if (trace != null) trace.RecordSpike();
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayAt(crackle, neuron.SomaPosition, 0.8f, Random.Range(0.9f, 1.15f));
            wand.Buzz(0.35f, 0.05f);          // the hand that holds the wand
            RefreshStatus();
        }

        void RefreshStatus()
        {
            if (statusText == null) return;
            string light = wand != null && wand.IsLightOn ? (neuron != null && neuron.IsIlluminated ? "ON, on the neuron" : "ON, missing the neuron") : "off";
            statusText.text =
                $"Pulse rate: <b>{(dial != null ? dial.Rate : 0)} per second</b>\n" +
                $"Light: {light}\n" +
                $"Spikes: <b>{(neuron != null ? neuron.SpikeTotal : 0)}</b>   Missed pulses: {missed}";
        }

        void Update()
        {
            // keep the "Light:" line fresh while the beam moves on or off the neuron
            if (statusText != null && wand != null && wand.IsLightOn) RefreshStatus();
        }
    }
}
