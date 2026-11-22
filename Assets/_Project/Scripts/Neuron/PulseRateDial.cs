using System;
using TMPro;
using Unity.VRTemplate;
using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// The pulse-rate dial: 5 / 10 / 20 / 30 pulses per second. Uses the VR template's XRKnob (grab and twist it).
    /// The knob's angle increment snaps it to four positions. SetIndex() sets it from code, so the
    /// on-screen buttons and the tests can also change the rate.
    /// </summary>
    public class PulseRateDial : MonoBehaviour
    {
        [SerializeField] XRKnob knob;
        [SerializeField] TMP_Text label;
        [SerializeField] int[] rates = { 5, 10, 20, 30 };
        [SerializeField] int startIndex = 1;

        int index = -1;

        /// <summary>Raised when the rate changes (argument: pulses per second).</summary>
        public event Action<int> RateChanged;

        public int Rate => rates[Mathf.Clamp(index, 0, rates.Length - 1)];
        public int Index => index;
        public int[] Rates => rates;

        void Start()
        {
            if (knob != null) knob.onValueChange.AddListener(OnKnobChanged);
            SetIndex(startIndex);
        }

        void OnDestroy()
        {
            if (knob != null) knob.onValueChange.RemoveListener(OnKnobChanged);
        }

        public void SetIndex(int i)
        {
            i = Mathf.Clamp(i, 0, rates.Length - 1);
            if (knob != null) knob.value = i / (float)(rates.Length - 1);
            Apply(i);
        }

        void OnKnobChanged(float value)
        {
            Apply(Mathf.RoundToInt(value * (rates.Length - 1)));
        }

        void Apply(int i)
        {
            if (i == index) return;
            index = i;
            if (label != null) label.text = $"{Rate}<size=55%> /s</size>";
            RateChanged?.Invoke(Rate);
        }
    }
}
