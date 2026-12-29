// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Sky;
using Zetori.World;
using Zetori.Zfx.Shaders;

namespace Zetori.Zfx.Effects.Engine.Drawing
{
    internal sealed class EffectLighting
    {
        private const float SunShare = 0.62f;
        private const float MoonShare = 0.16f;
        private const float ClearShare = 0.55f;
        private const float RainRate = 0.35f;

        private static readonly int Sun = Shader.PropertyToID("_ZfxEffectSun");
        private static readonly int SunColor = Shader.PropertyToID("_ZfxEffectSunColor");
        private static readonly int SkyColor = Shader.PropertyToID("_ZfxEffectSkyColor");
        private static readonly int GroundColor = Shader.PropertyToID("_ZfxEffectGroundColor");

        private static readonly Color DaySky = new Color(0.5f, 0.54f, 0.6f);
        private static readonly Color DayGround = new Color(0.27f, 0.25f, 0.21f);
        private static readonly Color NightSky = new Color(0.085f, 0.12f, 0.3f);
        private static readonly Color NightGround = new Color(0.05f, 0.065f, 0.12f);
        private static readonly Color RelitNightSky = new Color(0.05f, 0.062f, 0.092f);
        private static readonly Color RelitNightGround = new Color(0.026f, 0.031f, 0.044f);

        private float rain;

        internal float Rain => rain;

        internal void Apply(float deltaTime)
        {
            bool read = TimeManager.TryReadEnvironment(out int slot, out bool raining);
            rain = Mathf.MoveTowards(rain, read && raining ? 1f : 0f, RainRate * deltaTime);
            Apply(SkyController.Lighting ?? GameSkyLight.At(read ? SkyMoments.At(slot) : SkyMoment.Day, null), rain, ZfxController.Relit);
        }

        internal static void Apply(in SkyLighting sky, float rain, bool relit)
        {
            float clear = 1f - rain * ClearShare;
            float warmth = Mathf.Clamp01(1f - sky.LightDirection.y * 2f) * (1f - sky.Night);
            Color sun = sky.SunColor.linear * (sky.SunLight * clear * Mathf.Lerp(SunShare, MoonShare, sky.Night));
            Color above = Color.Lerp(Color.Lerp(DaySky, DaySky * sky.SunColor.linear, warmth * 0.5f) * Mathf.Lerp(1f, 0.6f, warmth), relit ? RelitNightSky : NightSky, sky.Night);
            Color below = Color.Lerp(DayGround * Mathf.Lerp(1f, 0.6f, warmth), relit ? RelitNightGround : NightGround, sky.Night);
            Shader.SetGlobalVector(Sun, sky.LightDirection);
            Shader.SetGlobalVector(SunColor, sun);
            Shader.SetGlobalVector(SkyColor, above * Mathf.Lerp(1f, 0.75f, rain));
            Shader.SetGlobalVector(GroundColor, below);
        }
    }
}
