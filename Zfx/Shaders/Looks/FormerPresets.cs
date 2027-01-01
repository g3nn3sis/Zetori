// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Sky;

namespace Zetori.Zfx.Shaders.Looks
{
    internal static class FormerPresets
    {
        private static readonly ZfxLook NaturalBefore = new ZfxLook
        {
            [ZfxControl.Exposure] = -0.2f, [ZfxControl.Contrast] = 0.08f, [ZfxControl.Filmic] = 0.7f, [ZfxControl.Fog] = 0.2f, [ZfxControl.BloomThreshold] = 2.65f,
            [ZfxControl.Vibrance] = 0.12f, [ZfxControl.Temperature] = 0f, [ZfxControl.Vignette] = 0.2f
        };

        private static readonly ZfxPreset[] all =
        {
            new ZfxPreset(ZfxPresets.DefaultName, string.Empty, NaturalBefore),
            new ZfxPreset("First Light", string.Empty, NaturalBefore,
                (ZfxControl.Fog, 0.3f), (ZfxControl.FogHeight, 2.5f), (ZfxControl.LiveRays, 1.2f), (ZfxControl.Puddles, 0.2f), (ZfxControl.Exposure, 0f)) { Sky = SkyScene.At(7f, 0.9f, haze: 1.3f) },
            new ZfxPreset("Summer Noon", string.Empty, NaturalBefore,
                (ZfxControl.CloudShadows, 0.6f), (ZfxControl.Fog, 0f), (ZfxControl.DistanceHaze, 0.2f), (ZfxControl.LiveRays, 0.2f), (ZfxControl.Puddles, 0f), (ZfxControl.Exposure, -0.3f)) { Sky = SkyScene.At(13f, 1.25f, haze: 0.8f) },
            new ZfxPreset("Morning Mist", string.Empty, NaturalBefore,
                (ZfxControl.Fog, 0.45f), (ZfxControl.FogHeight, 7f), (ZfxControl.FogSkyColor, 0.7f), (ZfxControl.DistanceHaze, 0.3f), (ZfxControl.LiveRays, 2f), (ZfxControl.Exposure, -0.1f)) { Sky = SkyScene.At(9.3f, 1f, haze: 1.8f) },
            new ZfxPreset("After The Rain", string.Empty, NaturalBefore,
                (ZfxControl.CloudShadows, 0.45f), (ZfxControl.Reflections, 0.9f), (ZfxControl.FloorGloss, 0.3f), (ZfxControl.WallGloss, 0.14f), (ZfxControl.Puddles, 0.7f), (ZfxControl.Roughness, 0.14f), (ZfxControl.FogHeight, 2f), (ZfxControl.Exposure, 0f)) { Sky = SkyScene.At(15.2f, 1.75f) },
            new ZfxPreset("Last Light", string.Empty, NaturalBefore,
                (ZfxControl.Exposure, 0.1f), (ZfxControl.LiveRays, 1.1f)) { Sky = SkyScene.At(17f, 1f, haze: 1.2f) },
            new ZfxPreset("Afterglow", string.Empty, NaturalBefore,
                (ZfxControl.Puddles, 0.3f), (ZfxControl.Reflections, 0.6f), (ZfxControl.FogHeight, 3f), (ZfxControl.BloomThreshold, 1.4f), (ZfxControl.Exposure, 0.2f)) { Sky = SkyScene.At(18.15f, 1f, MoonChoice.Crescent, stars: 1.3f) },
            new ZfxPreset("Full Moon", string.Empty, NaturalBefore,
                (ZfxControl.SunLight, 1.2f), (ZfxControl.CloudShadows, 0.3f), (ZfxControl.Fog, 0.3f), (ZfxControl.FogHeight, 3f), (ZfxControl.Puddles, 0.2f), (ZfxControl.BloomThreshold, 1f), (ZfxControl.EyeAdjustment, 0.6f), (ZfxControl.Exposure, 0.1f)) { Sky = SkyScene.At(22.5f, 0.9f, MoonChoice.Full, stars: 1.2f) },
            new ZfxPreset("Milky Way", string.Empty, NaturalBefore,
                (ZfxControl.Puddles, 0.3f), (ZfxControl.Reflections, 0.7f), (ZfxControl.Fog, 0.15f), (ZfxControl.FogHeight, 2f), (ZfxControl.BloomThreshold, 1f), (ZfxControl.EyeAdjustment, 0.6f), (ZfxControl.Exposure, 0f)) { Sky = SkyScene.At(0f, 0.25f, stars: 1.5f, galaxy: 1.6f, haze: 0.6f) },
            new ZfxPreset("First Light", string.Empty, ClassicLook.Look,
                (ZfxControl.Fog, 0.3f), (ZfxControl.FogHeight, 2.5f), (ZfxControl.LiveRays, 1f), (ZfxControl.Puddles, 0.25f), (ZfxControl.Saturation, -0.2f), (ZfxControl.Vibrance, 0f)) { Sky = SkyScene.At(7f, 0.9f, haze: 1.3f) },
            new ZfxPreset("Summer Noon", string.Empty, ClassicLook.Look,
                (ZfxControl.SunLight, 0.5f), (ZfxControl.CloudShadows, 0.5f), (ZfxControl.Fog, 0f), (ZfxControl.DistanceHaze, 0.2f), (ZfxControl.LiveRays, 0.2f), (ZfxControl.Puddles, 0f)) { Sky = SkyScene.At(13f, 1.25f, haze: 0.8f) },
            new ZfxPreset("Morning Mist", string.Empty, ClassicLook.Look,
                (ZfxControl.Fog, 0.42f), (ZfxControl.FogHeight, 7f), (ZfxControl.FogSkyColor, 0.7f), (ZfxControl.DistanceHaze, 0.3f), (ZfxControl.LiveRays, 1.8f)) { Sky = SkyScene.At(9.3f, 1f, haze: 1.8f) },
            new ZfxPreset("After The Rain", string.Empty, ClassicLook.Look,
                (ZfxControl.CloudShadows, 0.45f), (ZfxControl.Reflections, 0.9f), (ZfxControl.FloorGloss, 0.3f), (ZfxControl.WallGloss, 0.14f), (ZfxControl.Puddles, 0.75f), (ZfxControl.Roughness, 0.14f), (ZfxControl.FogHeight, 2f)) { Sky = SkyScene.At(16f, 1.75f) },
            new ZfxPreset("Last Light", string.Empty, ClassicLook.Look) { Sky = SkyScene.At(17f, 1f, haze: 1.2f) },
            new ZfxPreset("Afterglow", string.Empty, ClassicLook.Look,
                (ZfxControl.SkyLight, 0.6f), (ZfxControl.Puddles, 0.35f), (ZfxControl.Reflections, 0.6f), (ZfxControl.FogHeight, 3f), (ZfxControl.BloomThreshold, 1.4f), (ZfxControl.Exposure, 0.2f), (ZfxControl.Saturation, -0.12f), (ZfxControl.Vibrance, 0f), (ZfxControl.Temperature, -0.1f), (ZfxControl.Tint, -0.05f)) { Sky = SkyScene.At(18.15f, 1f, MoonChoice.Crescent, stars: 1.3f) },
            new ZfxPreset("Full Moon", string.Empty, ClassicLook.Look,
                (ZfxControl.SunLight, 1.2f), (ZfxControl.CloudShadows, 0.3f), (ZfxControl.Fog, 0.3f), (ZfxControl.FogHeight, 3f), (ZfxControl.Puddles, 0.3f), (ZfxControl.BloomThreshold, 1f), (ZfxControl.EyeAdjustment, 0.75f), (ZfxControl.Saturation, -0.4f), (ZfxControl.Vibrance, 0f), (ZfxControl.Temperature, 0f), (ZfxControl.Tint, 0f)) { Sky = SkyScene.At(22.5f, 0.9f, MoonChoice.Full, stars: 1.2f) },
            new ZfxPreset("Milky Way", string.Empty, ClassicLook.Look,
                (ZfxControl.SkyLight, 0.45f), (ZfxControl.Puddles, 0.4f), (ZfxControl.Reflections, 0.7f), (ZfxControl.Fog, 0.15f), (ZfxControl.FogHeight, 2f), (ZfxControl.BloomThreshold, 1f), (ZfxControl.EyeAdjustment, 0.85f), (ZfxControl.Exposure, -0.25f), (ZfxControl.Saturation, -0.35f), (ZfxControl.Vibrance, 0f), (ZfxControl.Temperature, 0f), (ZfxControl.Tint, 0f)) { Sky = SkyScene.At(0f, 0.25f, stars: 1.5f, galaxy: 1.6f, haze: 0.6f) }
        };

        internal static IEnumerable<ZfxPreset> Named(string name) => all.Where(preset => preset.Name == name);
    }
}
