#if UNITY_EDITOR || UNITY_STANDALONE
namespace LightSwitch
{
    /// <summary>
    /// Demo Mode for the lab bench. Same keys and the same 60-second autoplay as the classic Causal Lab (they call the same controller methods, and the
    /// bench tools follow the model), with camera views for the bench scene.
    ///   1-4 group   J/K predict   F fire   M mouse (learned/control)   B/N/L light   O tone   G stage B   U wand   ENTER claim   T question   F4 restart   P autoplay
    /// </summary>
    public class BenchDemoMode : CausalLabDemoMode
    {
        // desktop only: start looking at the bench the way a standing player looks down at it (a headset user just looks)
        void Start() { if (!UnityEngine.XR.XRSettings.isDeviceActive) SetView(0, true); }

        // index 1 is where the autoplay starts, 2 = claim form, 3 = partner, 4 = results (the classic autoplay uses these numbers)
        protected override CamView[] Views => new[]
        {
            new CamView("Wide", 0f, 6f, 74f),
            new CamView("Bench", 0f, 10f, 66f),
            new CamView("Board", -22f, -12f, 50f),
            new CamView("Partner", 24f, -8f, 50f),
            new CamView("Results", -22f, -10f, 52f),
        };

        protected override string HintText =>
            "BENCH DEMO   1-4 group   J/K card   F fire   M chamber   B/N/L light   O bell   G stage B   U wand   ENTER claim   T question   F4 restart   P autoplay";
    }
}
#else
namespace LightSwitch
{
    public class BenchDemoMode : CausalLabDemoMode { }
}
#endif
