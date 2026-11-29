using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightSwitch
{

    /// <summary>Emission on a URP/Lit renderer through a property block (the material must have _EMISSION enabled). Only active things call it.</summary>
    public static class BenchGlow
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseId = Shader.PropertyToID("_BaseColor");
        static MaterialPropertyBlock block;

        public static void Emit(Renderer r, Color hdr)
        {
            if (r == null) return;
            block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(block); block.SetColor(EmissionId, hdr); r.SetPropertyBlock(block);
        }

        public static void Tint(Renderer r, Color baseColor)
        {
            if (r == null) return;
            block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(block); block.SetColor(BaseId, baseColor); r.SetPropertyBlock(block);
        }
    }
}
