using UnityEngine;

namespace LightSwitch
{
    /// <summary>
    /// One shared colour palette for the whole experience ("bioluminescent microscopic world").
    /// Create the asset via Assets > Create > Light Switch > Palette. Other scripts read colours from here
    /// so a colour change happens in one place.
    /// </summary>
    [CreateAssetMenu(fileName = "Palette", menuName = "Light Switch/Palette")]
    public class Palette : ScriptableObject
    {
        [Header("Environment")]
        public Color voidBackground = new Color(0.01f, 0.02f, 0.06f);   // deep navy-black
        public Color fog = new Color(0.02f, 0.05f, 0.12f);              // soft navy fog
        public Color dust = new Color(0.35f, 0.7f, 1f, 0.5f);           // floating particles

        [Header("Hero light (emissive, use HDR intensity in materials)")]
        public Color cyan = new Color(0.1f, 0.9f, 1f);
        public Color blue = new Color(0.1f, 0.35f, 1f);
        public Color blueLight = new Color(0.25f, 0.55f, 1f);           // the wand's blue pulse

        [Header("Chemistry / signals")]
        public Color silenceAmber = new Color(1f, 0.82f, 0.25f);        // silencing light: much lighter than blue, different from the ion orange
        public Color tone = new Color(0.85f, 0.8f, 1f);                 // warning tone (soft lilac)
        public Color ion = new Color(1f, 0.45f, 0.15f);                 // warm orange-red, positive ions (+)
        public Color signal = new Color(0.6f, 1f, 0.95f);               // spike travelling along an axon

        [Header("Cells and bodies (light carries meaning: only active things glow)")]
        public Color neuronBody = new Color(0.03f, 0.10f, 0.24f);       // soma / fibres at rest
        public Color neuronTip = new Color(0.01f, 0.03f, 0.08f);        // far ends fade darker = depth
        public Color membrane = new Color(0.08f, 0.35f, 0.6f);          // translucent lipid membrane
        public Color channelA = new Color(0.30f, 0.32f, 0.9f);          // channel half +X
        public Color channelB = new Color(0.10f, 0.55f, 0.95f);         // channel half -X
        public Color algaeGreen = new Color(0.10f, 0.55f, 0.14f);
        public Color algaeLight = new Color(0.35f, 0.75f, 0.28f);       // flagella
        public Color eyespotRed = new Color(1.0f, 0.06f, 0.1f);         // not the ion orange
        public Color mouseFur = new Color(0.80f, 0.76f, 0.72f);         // light warm grey: contrast on a dark floor
        public Color mousePink = new Color(0.92f, 0.55f, 0.6f);
        public Color neutralGrey = new Color(0.30f, 0.31f, 0.33f);      // controllers, wand body (blue is reserved for light)

        [Header("UI")]
        public Color panelBackground = new Color(0.02f, 0.05f, 0.1f, 0.85f);
        public Color panelBorder = new Color(0.1f, 0.9f, 1f, 0.9f);
        public Color textPrimary = new Color(0.92f, 0.98f, 1f);
        public Color textMuted = new Color(0.6f, 0.75f, 0.85f);
        public Color success = new Color(0.3f, 1f, 0.6f);
        public Color warning = new Color(1f, 0.75f, 0.2f);
        public Color danger = new Color(1f, 0.3f, 0.35f);

        /// <summary>Make an HDR emissive colour (intensity above 1 makes it glow with bloom).</summary>
        public static Color Glow(Color c, float intensity)
        {
            return new Color(c.r * intensity, c.g * intensity, c.b * intensity, c.a);
        }
    }
}
