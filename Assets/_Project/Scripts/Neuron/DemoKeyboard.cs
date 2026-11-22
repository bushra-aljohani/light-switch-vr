using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightSwitch
{
    /// <summary>
    /// Easy keyboard mode for trying the Neuron scene in the Editor (and for the demo video) without a headset:
    ///   hold SPACE            -> the wand points at the neuron and shines blue light
    ///   hold SHIFT + SPACE    -> shines light but points AWAY from the neuron (the control test)
    ///   keys 1 2 3 4          -> 5, 10, 20, 30 pulses per second
    /// It does nothing while the wand is being held in a hand.
    /// </summary>
    public class DemoKeyboard : MonoBehaviour
    {
        [SerializeField] LightWand wand;
        [SerializeField] NeuronCell neuron;
        [SerializeField] PulseRateDial dial;

        XRGrabInteractable grab;
        bool keyboardLight;

        void Start()
        {
            if (wand != null) grab = wand.GetComponent<XRGrabInteractable>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || wand == null) return;

            if (dial != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) dial.SetIndex(0);
                if (kb.digit2Key.wasPressedThisFrame) dial.SetIndex(1);
                if (kb.digit3Key.wasPressedThisFrame) dial.SetIndex(2);
                if (kb.digit4Key.wasPressedThisFrame) dial.SetIndex(3);
            }

            if (grab != null && grab.isSelected) return;    // a hand is holding the wand: leave it alone

            bool space = kb.spaceKey.isPressed;
            bool away = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            if (space)
            {
                Vector3 dir = away || neuron == null ? Vector3.up : neuron.SomaPosition - wand.Tip.position;
                wand.transform.rotation = Quaternion.LookRotation(dir);
                wand.SetLight(true);
                keyboardLight = true;
            }
            else if (keyboardLight)
            {
                wand.SetLight(false);
                keyboardLight = false;
            }
        }
    }
}
