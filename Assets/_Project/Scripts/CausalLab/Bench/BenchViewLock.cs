#if UNITY_EDITOR || UNITY_STANDALONE
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightSwitch
{
    /// <summary>
    /// Desktop only (XR Device Simulator): while a tool is held (a card, the dial, the wand...) the mouse no longer turns the view, so it cannot
    /// slide away while the player aims or clicks. Holding Left Shift or Space (the simulator's keys for moving a controller) gives the mouse back to
    /// the controller. F2 puts the view back (Demo Mode). The simulator's own mouse speeds are restored when nothing is held.
    /// </summary>
    public class BenchViewLock : MonoBehaviour
    {
        XRDeviceSimulator sim;
        NearFarInteractor[] hands;
        float nextSearch, savedX = -1f, savedY = -1f;
        bool locked;

        void Update()
        {
            if (sim == null && Time.unscaledTime > nextSearch)
            {
                sim = FindFirstObjectByType<XRDeviceSimulator>(); nextSearch = Time.unscaledTime + 2f;
                if (sim != null) { savedX = sim.mouseXRotateSensitivity; savedY = sim.mouseYRotateSensitivity; }
            }
            if (sim == null) return;
            if (hands == null || hands.Length == 0) hands = FindObjectsByType<NearFarInteractor>(FindObjectsSortMode.None);
            bool held = false;
            foreach (var h in hands) if (h != null && h.hasSelection) held = true;
            var kb = Keyboard.current;
            bool moveHands = kb != null && (kb.leftShiftKey.isPressed || kb.spaceKey.isPressed);
            bool want = held && !moveHands;
            if (want == locked) return;
            locked = want;
            sim.mouseXRotateSensitivity = want ? 0f : savedX;
            sim.mouseYRotateSensitivity = want ? 0f : savedY;
        }

        void OnDisable()
        {
            if (sim != null && savedX >= 0f) { sim.mouseXRotateSensitivity = savedX; sim.mouseYRotateSensitivity = savedY; }
        }
    }
}
#else
namespace LightSwitch { public class BenchViewLock : UnityEngine.MonoBehaviour { } }
#endif
