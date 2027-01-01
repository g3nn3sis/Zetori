// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Looks
{
    internal static class ClassicLook
    {
        private static readonly (ZfxControl Control, float Value)[] changes =
        {
            (ZfxControl.OwnLight, 0f), (ZfxControl.LampLight, 0f), (ZfxControl.LampColor, 1f), (ZfxControl.SnowSparkle, 0f), (ZfxControl.Materials, 0f), (ZfxControl.MapLight, 0f), (ZfxControl.RoomAir, 0f), (ZfxControl.Clarity, 0f), (ZfxControl.SkyLight, 0.26f), (ZfxControl.SunShadows, 0.4f), (ZfxControl.WorldShadows, 0.9f), (ZfxControl.CloudShadows, 0.1f),
            (ZfxControl.Reflections, 0.38f), (ZfxControl.FloorGloss, 0.15f), (ZfxControl.WallGloss, 0.06f), (ZfxControl.Puddles, 0.1f), (ZfxControl.Roughness, 0.2f), (ZfxControl.FogSkyColor, 0.5f),
            (ZfxControl.SunRays, 0.8f), (ZfxControl.DistanceHaze, 0.12f), (ZfxControl.SunDust, 1.2f), (ZfxControl.Bloom, 0.48f), (ZfxControl.BloomSpread, 0.3f), (ZfxControl.Exposure, 0.04f),
            (ZfxControl.Contrast, -0.04f), (ZfxControl.Saturation, 0.16f), (ZfxControl.Temperature, -0.21f), (ZfxControl.Tint, 0.16f), (ZfxControl.Filmic, 0.28f), (ZfxControl.Sharpen, 0.55f),
            (ZfxControl.Vignette, 0.95f), (ZfxControl.MotionBlur, 0.37f), (ZfxControl.Fog, 0.2f), (ZfxControl.BloomThreshold, 2.65f), (ZfxControl.Vibrance, 0.12f)
        };

        internal static ZfxLook Look { get; } = Create();

        private static ZfxLook Create()
        {
            var look = new ZfxLook();
            foreach ((ZfxControl control, float value) in changes) look[control] = value;
            return look;
        }
    }
}
