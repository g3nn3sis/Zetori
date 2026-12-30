// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Shared.Assets;

namespace Zetori.Zfx.Effects.Engine.Drawing
{
    internal static class EffectMaterials
    {
        private const string Loose = "EFFECT_LOOSE";
        private const int AfterOpaqueCopy = (int)RenderQueue.Transparent - 482;

        internal static readonly int Tint = Shader.PropertyToID("_EffectTint");
        internal static readonly int Glow = Shader.PropertyToID("_EffectGlow");
        internal static readonly int Softness = Shader.PropertyToID("_EffectSoftness");
        internal static readonly int Lift = Shader.PropertyToID("_EffectLift");
        internal static readonly int Strength = Shader.PropertyToID("_EffectStrength");
        internal static readonly int Pace = Shader.PropertyToID("_EffectPace");
        internal static readonly int Anchor = Shader.PropertyToID("_EffectAnchor");

        private static readonly int Sheet = Shader.PropertyToID("_EffectSheet");
        private static readonly int Frames = Shader.PropertyToID("_EffectFrames");
        private static readonly string[] Keywords = Enum.GetNames(typeof(EffectLook)).Select(name => $"EFFECT_{name.ToUpperInvariant()}").ToArray();
        private static readonly string[] Shaders = { ShaderLibrary.Effect, ShaderLibrary.EffectBend, ShaderLibrary.EffectSolid, ShaderLibrary.EffectGlow, ShaderLibrary.EffectPatch, ShaderLibrary.Fire, ShaderLibrary.Coals, ShaderLibrary.FirePlume };

        internal static bool Available
        {
            get
            {
                foreach (string shader in Shaders)
                    if (ShaderLibrary.Find(shader) == null) return false;
                return true;
            }
        }

        internal static Material? Create(EffectLook look, bool loose = true, EffectSheet sheet = EffectSheet.Own)
        {
            Shader? shader = ShaderLibrary.Find(ShaderOf(look));
            if (shader == null) return null;
            var material = new Material(shader) { name = $"Zetori {look}", hideFlags = HideFlags.HideAndDontSave };
            if (look != EffectLook.Glow) material.EnableKeyword(Keywords[(int)look]);
            if (loose && EffectLooks.IsSolid(look)) material.EnableKeyword(Loose);
            if (look == EffectLook.Molten) material.renderQueue = AfterOpaqueCopy;
            if (SheetOf(look, sheet) is not (string picture, Vector4 frames)) return material;
            material.SetTexture(Sheet, ShaderLibrary.Picture(picture));
            material.SetVector(Frames, frames);
            return material;
        }

        private static string ShaderOf(EffectLook look)
        {
            if (look == EffectLook.Glow) return ShaderLibrary.EffectGlow;
            if (EffectLooks.IsPatch(look)) return ShaderLibrary.EffectPatch;
            if (EffectLooks.IsSolid(look)) return ShaderLibrary.EffectSolid;
            return EffectLooks.Bends(look) ? ShaderLibrary.EffectBend : ShaderLibrary.Effect;
        }

        private static (string Picture, Vector4 Frames)? SheetOf(EffectLook look, EffectSheet sheet) => look switch
        {
            EffectLook.Puff => (ShaderLibrary.Smoke, new Vector4(8f, 8f, 63f, 0f)),
            EffectLook.Burst => (ShaderLibrary.Impact, new Vector4(6f, 6f, 35f, 0f)),
            EffectLook.Splatter => (ShaderLibrary.Burst, new Vector4(6f, 4f, 23f, 0f)),
            EffectLook.Crown when sheet == EffectSheet.Burst => (ShaderLibrary.Burst, new Vector4(6f, 4f, 23f, 0f)),
            EffectLook.Crown => (ShaderLibrary.Splash, new Vector4(8f, 5f, 39f, 0f)),
            _ => null
        };
    }
}
