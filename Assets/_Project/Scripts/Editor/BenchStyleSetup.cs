using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace LightSwitch.EditorTools
{
    /// <summary>
    /// Sets up the bench's design assets from the free sources in Assets/ThirdParty: the Inter font (OFL) becomes three TextMeshPro SDF font assets
    /// (Regular, SemiBold, Bold) in Resources/BenchStyle, and the Lucide icon PNGs (ISC) get sprite import settings. Run once; safe to run again.
    /// </summary>
    public static class BenchStyleSetup
    {
        const string OutDir = "Assets/_Project/Resources/BenchStyle/";
        const string IconDir = "Assets/ThirdParty/Lucide/Resources/Lucide";

        [MenuItem("Tools/Light Switch/Build/Bench Style Assets")]
        public static void Run()
        {
            Directory.CreateDirectory(OutDir);
            ImportIcons();
            MakeFont("Inter-Regular", "Inter Regular SDF");
            MakeFont("Inter-SemiBold", "Inter SemiBold SDF");
            MakeFont("Inter-Bold", "Inter Bold SDF");
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[BenchStyle] fonts and icons ready");
        }

        static void ImportIcons()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { IconDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.isReadable = true; ti.filterMode = FilterMode.Bilinear;
                ti.maxTextureSize = 256; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.spritePixelsPerUnit = 200f;
                var st = new TextureImporterSettings(); ti.ReadTextureSettings(st); st.spriteMeshType = SpriteMeshType.FullRect; ti.SetTextureSettings(st);   // a plain quad, not a traced outline (hundreds of triangles per icon)
                ti.SaveAndReimport();
            }
        }

        static void MakeFont(string source, string assetName)
        {
            string path = OutDir + assetName + ".asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) return;
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/Inter/" + source + ".ttf");
            if (font == null) { Debug.LogError("[BenchStyle] font not found: " + source); return; }
            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = assetName;
            AssetDatabase.CreateAsset(fa, path);
            fa.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            foreach (var t in fa.atlasTextures) { t.name = assetName + " Atlas"; AssetDatabase.AddObjectToAsset(t, fa); }
            fa.TryAddCharacters(" ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,:;!?'\"-_+=/()[]%&*<>→←↑↓·•…—–×✓");
            EditorUtility.SetDirty(fa);
        }
    }
}
