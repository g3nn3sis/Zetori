// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Assets;

namespace Zetori.Zfx.Effects.Engine.Drawing
{
    internal static class EffectMaterials
    {
        private const string Loose = "EFFECT_LOOSE";

        internal static readonly int Tint = Shader.PropertyToID("_EffectTint");
        internal static readonly int Glow = Shader.PropertyToID("_EffectGlow");
        internal static readonly int Softness = Shader.PropertyToID("_EffectSoftness");
        internal static readonly int Lift = Shader.PropertyToID("_EffectLift");
        internal static readonly int Strength = Shader.PropertyToID("_EffectStrength");

        private static readonly int Sheet = Shader.PropertyToID("_EffectSheet");
        private static readonly int Frames = Shader.PropertyToID("_EffectFrames");
        private static readonly string[] Keywords = Enum.GetNames(typeof(EffectLook)).Select(name => $"EFFECT_{name.ToUpperInvariant()}").ToArray();

        internal static bool Available => ShaderLibrary.Find(ShaderLibrary.Effect) != null && ShaderLibrary.Find(ShaderLibrary.EffectBend) != null
            && ShaderLibrary.Find(ShaderLibrary.EffectSolid) != null && ShaderLibrary.Find(ShaderLibrary.EffectGlow) != null;

        internal static Material? Create(EffectLook look, bool loose = true)
        {
            Shader? shader = ShaderLibrary.Find(ShaderOf(look));
            if (shader == null) return null;
            var material = new Material(shader) { name = $"Zetori {look}", hideFlags = HideFlags.HideAndDontSave };
            if (look != EffectLook.Glow) material.EnableKeyword(Keywords[(int)look]);
            if (loose && EffectLooks.IsSolid(look)) material.EnableKeyword(Loose);
            if (SheetOf(look) is not (string picture, Vector4 frames)) return material;
            material.SetTexture(Sheet, ShaderLibrary.Picture(picture));
            material.SetVector(Frames, frames);
            return material;
        }

        private static string ShaderOf(EffectLook look)
        {
            if (look == EffectLook.Glow) return ShaderLibrary.EffectGlow;
            if (EffectLooks.IsSolid(look)) return ShaderLibrary.EffectSolid;
            return EffectLooks.Bends(look) ? ShaderLibrary.EffectBend : ShaderLibrary.Effect;
        }

        private static (string Picture, Vector4 Frames)? SheetOf(EffectLook look) => look switch
        {
            EffectLook.Flame => (ShaderLibrary.Flame, new Vector4(8f, 8f, 64f, 1f)),
            EffectLook.Puff => (ShaderLibrary.Smoke, new Vector4(8f, 8f, 63f, 0f)),
            EffectLook.Crown => (ShaderLibrary.Splash, new Vector4(8f, 4f, 31f, 0f)),
            _ => null
        };
    }
}
