using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace LightSwitch
{
    /// <summary>
    /// Small helper to vibrate controllers. Works with the HapticImpulsePlayer components that
    /// the XR rig's controllers already have. Safe to call in the Editor (does nothing without a headset).
    /// </summary>
    public static class HapticsHelper
    {
        /// <summary>Vibrate one controller. Pass any object under that controller (e.g. the wand).</summary>
        public static bool Pulse(Component underController, float amplitude = 0.5f, float duration = 0.1f)
        {
            if (underController == null) return false;
            var player = underController.GetComponentInParent<HapticImpulsePlayer>();
            return player != null && player.SendHapticImpulse(Mathf.Clamp01(amplitude), duration);
        }

        /// <summary>Vibrate every controller in the scene (used for scene-wide events).</summary>
        public static void PulseAll(float amplitude = 0.4f, float duration = 0.1f)
        {
            var players = Object.FindObjectsByType<HapticImpulsePlayer>();
            foreach (var p in players)
                p.SendHapticImpulse(Mathf.Clamp01(amplitude), duration);
        }
    }
}
