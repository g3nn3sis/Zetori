// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Sky;

namespace Zetori.Zfx.Shaders.Looks
{
    internal static class ZfxPresets
    {
        internal const string DefaultName = "Natural";
        internal const string ClearView = "Clear View";

        private static readonly ZfxPreset[] all =
        {
            new ZfxPreset(DefaultName, "Gorilla Tag in real light: strong sun and long shadows, sunbeams, glowing leaves and deep contrast."),
            new ZfxPreset(ClearView, "For ranked play: crisp, bright and easy to read, and the lightest on your PC.",
                (ZfxControl.Occlusion, 0f), (ZfxControl.Bounce, 0f), (ZfxControl.SkyLight, 0f), (ZfxControl.SunLight, 0f), (ZfxControl.SunShadows, 0f), (ZfxControl.WorldShadows, 0f), (ZfxControl.CloudShadows, 0f), (ZfxControl.LeafGlow, 0f), (ZfxControl.SurfaceDetail, 0f),
                (ZfxControl.Reflections, 0f), (ZfxControl.FloorGloss, 0f), (ZfxControl.WallGloss, 0f), (ZfxControl.Puddles, 0f), (ZfxControl.Fog, 0f), (ZfxControl.SunRays, 0f), (ZfxControl.LiveRays, 0f), (ZfxControl.DistanceHaze, 0f), (ZfxControl.SunDust, 0f), (ZfxControl.Bloom, 0f),
                (ZfxControl.Exposure, 0.18f), (ZfxControl.EyeAdjustment, 0f), (ZfxControl.Contrast, 0.2f), (ZfxControl.Filmic, 0f), (ZfxControl.ShadowTint, 0f), (ZfxControl.HighlightTint, 0f),
                (ZfxControl.Vignette, 0f), (ZfxControl.FocusBlur, 0f), (ZfxControl.MotionBlur, 0f)),
            new ZfxPreset("First Light", "The sun clears the treeline. Mist lies low, dew shines and every shadow runs long.",
                (ZfxControl.Fog, 0.3f), (ZfxControl.FogHeight, 2.5f), (ZfxControl.LiveRays, 1f), (ZfxControl.Puddles, 0.25f),
                (ZfxControl.Saturation, -0.2f), (ZfxControl.Vibrance, 0f))
            {
                Sky = SkyScene.At(7f, 0.9f, haze: 1.3f)
            },
            new ZfxPreset("Summer Noon", "High sun, deep blue sky and tall white clouds that trail their shade across the map.",
                (ZfxControl.SunLight, 0.5f), (ZfxControl.CloudShadows, 0.5f), (ZfxControl.Fog, 0f), (ZfxControl.DistanceHaze, 0.2f), (ZfxControl.LiveRays, 0.2f), (ZfxControl.Puddles, 0f))
            {
                Sky = SkyScene.At(13f, 1.25f, haze: 0.8f)
            },
            new ZfxPreset("Morning Mist", "Fog between the trunks, with the sun breaking through in wide beams.",
                (ZfxControl.Fog, 0.42f), (ZfxControl.FogHeight, 7f), (ZfxControl.FogSkyColor, 0.7f), (ZfxControl.DistanceHaze, 0.3f), (ZfxControl.LiveRays, 1.8f))
            {
                Sky = SkyScene.At(9.3f, 1f, haze: 1.8f)
            },
            new ZfxPreset("After The Rain", "Clouds break up over soaked ground. Puddles hold the sky and the air is washed clean.",
                (ZfxControl.CloudShadows, 0.45f), (ZfxControl.Reflections, 0.9f), (ZfxControl.FloorGloss, 0.3f), (ZfxControl.WallGloss, 0.14f), (ZfxControl.Puddles, 0.75f), (ZfxControl.Roughness, 0.14f), (ZfxControl.FogHeight, 2f))
            {
                Sky = SkyScene.At(16f, 1.75f)
            },
            new ZfxPreset("Last Light", "The sun sits on the horizon. Leaves burn gold and the ground is striped with shadow.")
            {
                Sky = SkyScene.At(17f, 1f, haze: 1.2f)
            },
            new ZfxPreset("Afterglow", "Just after sunset: violet sky, glowing cloud edges and the first stars.",
                (ZfxControl.SkyLight, 0.6f), (ZfxControl.Puddles, 0.35f), (ZfxControl.Reflections, 0.6f), (ZfxControl.FogHeight, 3f), (ZfxControl.BloomThreshold, 1.4f), (ZfxControl.Exposure, 0.2f),
                (ZfxControl.Saturation, -0.12f), (ZfxControl.Vibrance, 0f), (ZfxControl.Temperature, -0.1f), (ZfxControl.Tint, -0.05f))
            {
                Sky = SkyScene.At(18.15f, 1f, MoonChoice.Crescent, stars: 1.3f)
            },
            new ZfxPreset("Full Moon", "Silver light through the branches, sharp moon shadows and a bright night sky.",
                (ZfxControl.SunLight, 1.2f), (ZfxControl.CloudShadows, 0.3f), (ZfxControl.Fog, 0.3f), (ZfxControl.FogHeight, 3f), (ZfxControl.Puddles, 0.3f), (ZfxControl.BloomThreshold, 1f), (ZfxControl.EyeAdjustment, 0.75f),
                (ZfxControl.Saturation, -0.4f), (ZfxControl.Vibrance, 0f), (ZfxControl.Temperature, 0f), (ZfxControl.Tint, 0f))
            {
                Sky = SkyScene.At(22.5f, 0.9f, MoonChoice.Full, stars: 1.2f)
            },
            new ZfxPreset("Milky Way", "No moon and no clouds: thousands of stars and the galaxy from one side to the other.",
                (ZfxControl.SkyLight, 0.45f), (ZfxControl.Puddles, 0.4f), (ZfxControl.Reflections, 0.7f), (ZfxControl.Fog, 0.15f), (ZfxControl.FogHeight, 2f), (ZfxControl.BloomThreshold, 1f), (ZfxControl.EyeAdjustment, 0.85f),
                (ZfxControl.Exposure, -0.25f), (ZfxControl.Saturation, -0.35f), (ZfxControl.Vibrance, 0f), (ZfxControl.Temperature, 0f), (ZfxControl.Tint, 0f))
            {
                Sky = SkyScene.At(0f, 0.25f, stars: 1.5f, galaxy: 1.6f, haze: 0.6f)
            }
        };

        internal static IReadOnlyList<ZfxPreset> All => all;

        internal static ZfxPreset? Find(string name)
        {
            foreach (ZfxPreset preset in all)
                if (string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase)) return preset;
            return null;
        }
    }
}
