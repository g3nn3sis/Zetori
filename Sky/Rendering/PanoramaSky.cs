// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Sky.Rendering
{
    internal static class PanoramaSky
    {
        private const float DriftCycle = 0.022f;
        private const float HazeFalloff = 9f;
        private const float StarThreshold = 0.09f;
        private const float MaximumTime = 4096f;

        internal static void Share(SkyEntry from, Texture current, SkyEntry to, Texture coming, float blend, float rotation, in SkyScene scene)
        {
            float time = Mathf.Repeat(Time.time, MaximumTime);
            Vector3 sun = to.SunDirection(rotation);
            Color haze = Color.Lerp(from.Haze, to.Haze, blend);
            float hazeAmount = Mathf.Clamp01(Mathf.Lerp(from.HazeAmount, to.HazeAmount, blend) * scene.Haze);
            Shader.SetGlobalTexture(SkyUniforms.First, current);
            Shader.SetGlobalTexture(SkyUniforms.Second, coming);
            Shader.SetGlobalVector(SkyUniforms.Parameters, new Vector4(blend, rotation, scene.Brightness, HazeFalloff));
            Shader.SetGlobalVector(SkyUniforms.Motion, new Vector4(Mathf.Lerp(from.Drift, to.Drift, blend) * scene.CloudDrift, time * DriftCycle, time, 0f));
            Shader.SetGlobalVector(SkyUniforms.Tint, new Vector4(1f, 1f, 1f, scene.Saturation));
            Shader.SetGlobalVector(SkyUniforms.Haze, new Vector4(haze.linear.r, haze.linear.g, haze.linear.b, hazeAmount));
            Shader.SetGlobalVector(SkyUniforms.Stars, new Vector4(Mathf.Lerp(from.Stars, to.Stars, blend) * scene.Stars, StarThreshold, 1f, 0f));
            Shader.SetGlobalVector(SkyUniforms.Sun, new Vector4(sun.x, sun.y, sun.z, Mathf.Lerp(from.SunGlow, to.SunGlow, blend)));
            Shader.SetGlobalVector(SkyUniforms.SunColor, to.SunColor.linear);
            Shader.SetGlobalVector(SkyUniforms.Glow, new Vector4(Mathf.Lerp(from.Shimmer, to.Shimmer, blend), 0f, 0f, 0f));
        }

        internal static SkyLighting LightOf(SkyEntry entry, Texture map, float rotation, float brightness) =>
            new SkyLighting(map, rotation, brightness, entry.SunDirection(rotation), entry.LightDirection(rotation), entry.SunColor, entry.SunLight, entry.Haze, true, entry.Moment == SkyMoment.Night ? 1f : 0f);
    }
}
