// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Looks
{
    internal static class FormerNatural
    {
        private const float Tolerance = 0.0005f;

        private static readonly Dictionary<ZfxControl, float> replaced = new Dictionary<ZfxControl, float>
        {
            [ZfxControl.Occlusion] = 0.6f,
            [ZfxControl.Bounce] = 0.5f,
            [ZfxControl.Radius] = 3f,
            [ZfxControl.SkyLight] = 0.3f,
            [ZfxControl.SunLight] = 0.2f,
            [ZfxControl.Reflections] = 0.5f,
            [ZfxControl.FloorGloss] = 0.08f,
            [ZfxControl.WallGloss] = 0f,
            [ZfxControl.Puddles] = 0f,
            [ZfxControl.Roughness] = 0.35f,
            [ZfxControl.Fog] = 0.12f,
            [ZfxControl.FogHeight] = 14f,
            [ZfxControl.FogSkyColor] = 0.85f,
            [ZfxControl.SunRays] = 0.35f,
            [ZfxControl.LiveRays] = 0.35f,
            [ZfxControl.Bloom] = 0.35f,
            [ZfxControl.BloomThreshold] = 1.6f,
            [ZfxControl.BloomSpread] = 0.6f,
            [ZfxControl.Exposure] = 0f,
            [ZfxControl.Contrast] = 0.06f,
            [ZfxControl.Saturation] = 0.05f,
            [ZfxControl.Temperature] = 0f,
            [ZfxControl.Tint] = 0f,
            [ZfxControl.Filmic] = 0.35f,
            [ZfxControl.Sharpen] = 0.3f,
            [ZfxControl.Vignette] = 0.12f,
            [ZfxControl.FocusBlur] = 0f,
            [ZfxControl.MotionBlur] = 0f
        };

        internal static bool Matches(ZfxLook look)
        {
            for (int i = 0; i < ZfxControls.Count; i++)
            {
                var control = (ZfxControl)i;
                float former = replaced.TryGetValue(control, out float value) ? value : ZfxControls.Of(control).Default;
                if (Math.Abs(look[control] - former) > Tolerance) return false;
            }
            return true;
        }
    }
}
