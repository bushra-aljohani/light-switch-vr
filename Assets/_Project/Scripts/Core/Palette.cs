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
        public Color ion = new Color(1f, 0.45f, 0.15f);                 // warm orange-red, positive ions (+)
        public Color signal = new Color(0.6f, 1f, 0.95f);               // spike travelling along an axon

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
