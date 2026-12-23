// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Tuning
{
    internal static class EffectColors
    {
        private const float DisplayGamma = 2.2f;

        internal static Color Tint(Color color, Color tint)
        {
            float strength = ColorStrength.Of(color.r, color.g, color.b);
            return new Color(tint.r * strength, tint.g * strength, tint.b * strength, color.a);
        }

        internal static Color Grey(Color color) => Tint(color, Color.white);

        internal static Color Brighten(Color color, float brightness)
        {
            float factor = QualitySettings.activeColorSpace == ColorSpace.Linear ? Mathf.Pow(brightness, 1f / DisplayGamma) : brightness;
            return new Color(color.r * factor, color.g * factor, color.b * factor, color.a);
        }

        internal static Color Of(in EffectTuning tuning) =>
            tuning.Color is (float red, float green, float blue) ? new Color(red, green, blue) : Color.white;

        internal static ParticleSystem.MinMaxGradient Tint(ParticleSystem.MinMaxGradient colors, Color tint)
        {
            ParticleSystem.MinMaxGradient tinted = colors;
            tinted.colorMin = Tint(colors.colorMin, tint);
            tinted.colorMax = Tint(colors.colorMax, tint);
            if (colors.gradientMin != null) tinted.gradientMin = Tint(colors.gradientMin, tint);
            if (colors.gradientMax != null) tinted.gradientMax = Tint(colors.gradientMax, tint);
            return tinted;
        }

        internal static Gradient Tint(Gradient gradient, Color tint)
        {
            GradientColorKey[] keys = gradient.colorKeys;
            for (int i = 0; i < keys.Length; i++) keys[i].color = Tint(keys[i].color, tint);
            return WithKeys(gradient, keys);
        }

        internal static ParticleSystem.MinMaxGradient Copy(ParticleSystem.MinMaxGradient colors)
        {
            ParticleSystem.MinMaxGradient copy = colors;
            if (colors.gradientMin != null) copy.gradientMin = Copy(colors.gradientMin);
            if (colors.gradientMax != null) copy.gradientMax = Copy(colors.gradientMax);
            return copy;
        }

        internal static Gradient Copy(Gradient gradient) => WithKeys(gradient, gradient.colorKeys);

        internal static bool Same(ParticleSystem.MinMaxGradient a, ParticleSystem.MinMaxGradient b)
        {
            if (a.mode != b.mode) return false;
            return a.mode switch
            {
                ParticleSystemGradientMode.Color => a.colorMax == b.colorMax,
                ParticleSystemGradientMode.TwoColors => a.colorMin == b.colorMin && a.colorMax == b.colorMax,
                ParticleSystemGradientMode.TwoGradients => Same(a.gradientMin, b.gradientMin) && Same(a.gradientMax, b.gradientMax),
                _ => Same(a.gradientMax, b.gradientMax)
            };
        }

        internal static bool Same(Gradient? a, Gradient? b) => Equals(a, b);

        private static Gradient WithKeys(Gradient gradient, GradientColorKey[] keys) =>
            new Gradient { mode = gradient.mode, colorSpace = gradient.colorSpace, colorKeys = keys, alphaKeys = gradient.alphaKeys };
    }
}
