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
            new ZfxPreset(DefaultName, "Gorilla Tag in real light: a sun that casts shadows, wet ground, low mist and a crisp picture."),
            new ZfxPreset(ClearView, "For ranked play: crisp, bright and easy to read, and the lightest on your PC.",
                (ZfxControl.LiveRays, 0f), (ZfxControl.Occlusion, 0f), (ZfxControl.Bounce, 0f), (ZfxControl.SkyLight, 0f), (ZfxControl.SunLight, 0f), (ZfxControl.SunShadows, 0f),
                (ZfxControl.OwnLight, 0f), (ZfxControl.LampLight, 0f), (ZfxControl.WorldShadows, 0f), (ZfxControl.CloudShadows, 0f), (ZfxControl.LeafGlow, 0f), (ZfxControl.SurfaceDetail, 0f), (ZfxControl.DistanceHaze, 0f), (ZfxControl.SunDust, 0f), (ZfxControl.EyeAdjustment, 0f),
                (ZfxControl.Reflections, 0f), (ZfxControl.FloorGloss, 0f), (ZfxControl.Fog, 0f), (ZfxControl.SunRays, 0f), (ZfxControl.Bloom, 0f),
                (ZfxControl.Exposure, 0.18f), (ZfxControl.Contrast, 0.12f), (ZfxControl.Saturation, 0.08f), (ZfxControl.Vibrance, 0.25f), (ZfxControl.Filmic, 0f),
                (ZfxControl.ShadowTint, 0f), (ZfxControl.HighlightTint, 0f), (ZfxControl.Sharpen, 0.55f), (ZfxControl.Vignette, 0f),
                (ZfxControl.Radius, 3f), (ZfxControl.WallGloss, 0f), (ZfxControl.Puddles, 0f), (ZfxControl.Roughness, 0.35f), (ZfxControl.FogHeight, 14f), (ZfxControl.FogSkyColor, 0.85f), (ZfxControl.BloomThreshold, 1.6f), (ZfxControl.BloomSpread, 0.6f), (ZfxControl.Tint, 0f), (ZfxControl.FocusBlur, 0f), (ZfxControl.MotionBlur, 0f)),
            new ZfxPreset("First Light", "The sun clears the treeline. Mist lies low, dew shines and every shadow runs long.",
                (ZfxControl.SunLight, 0.55f), (ZfxControl.SkyLight, 0.6f), (ZfxControl.WorldShadows, 0.85f), (ZfxControl.CloudShadows, 0f), (ZfxControl.LeafGlow, 0.8f),
                (ZfxControl.Fog, 0.3f), (ZfxControl.FogHeight, 2.5f), (ZfxControl.FogSkyColor, 0.55f), (ZfxControl.DistanceHaze, 0.15f), (ZfxControl.SunRays, 0.6f), (ZfxControl.LiveRays, 1f), (ZfxControl.SunDust, 0.8f),
                (ZfxControl.Puddles, 0.25f), (ZfxControl.Bloom, 0.3f), (ZfxControl.BloomThreshold, 1.7f), (ZfxControl.BloomSpread, 0.6f), (ZfxControl.Contrast, 0.24f))
            {
                Sky = SkyScene.At(7f, 0.9f, haze: 1.3f)
            },
            new ZfxPreset("Summer Noon", "High sun, deep blue sky and tall white clouds that trail their shade across the map.",
                (ZfxControl.SunLight, 0.45f), (ZfxControl.SkyLight, 0.45f), (ZfxControl.WorldShadows, 0.85f), (ZfxControl.CloudShadows, 0.6f), (ZfxControl.LeafGlow, 0.5f),
                (ZfxControl.Fog, 0f), (ZfxControl.DistanceHaze, 0.22f), (ZfxControl.LiveRays, 0.15f), (ZfxControl.Puddles, 0f), (ZfxControl.FloorGloss, 0.05f), (ZfxControl.WallGloss, 0f), (ZfxControl.Reflections, 0.35f),
                (ZfxControl.Contrast, 0.18f), (ZfxControl.Vibrance, 0.18f))
            {
                Sky = SkyScene.At(13f, 1.25f, haze: 0.8f)
            },
            new ZfxPreset("Morning Mist", "Fog between the trunks, with the sun breaking through in wide beams.",
                (ZfxControl.SunLight, 0.4f), (ZfxControl.SkyLight, 0.6f), (ZfxControl.WorldShadows, 0.75f), (ZfxControl.CloudShadows, 0f), (ZfxControl.LeafGlow, 0.7f),
                (ZfxControl.Fog, 0.42f), (ZfxControl.FogHeight, 7f), (ZfxControl.FogSkyColor, 0.7f), (ZfxControl.DistanceHaze, 0.3f), (ZfxControl.SunRays, 0.7f), (ZfxControl.LiveRays, 2f), (ZfxControl.SunDust, 0.4f),
                (ZfxControl.Puddles, 0.3f), (ZfxControl.Contrast, 0.2f), (ZfxControl.Saturation, 0f))
            {
                Sky = SkyScene.At(9.3f, 1f, haze: 1.8f)
            },
            new ZfxPreset("After The Rain", "Clouds break up over soaked ground. Puddles hold the sky and the air is washed clean.",
                (ZfxControl.SunLight, 0.45f), (ZfxControl.SkyLight, 0.6f), (ZfxControl.WorldShadows, 0.7f), (ZfxControl.CloudShadows, 0.55f), (ZfxControl.LeafGlow, 0.5f),
                (ZfxControl.Reflections, 1f), (ZfxControl.FloorGloss, 0.35f), (ZfxControl.WallGloss, 0.16f), (ZfxControl.Puddles, 0.8f), (ZfxControl.Roughness, 0.14f),
                (ZfxControl.Fog, 0.2f), (ZfxControl.FogHeight, 2f), (ZfxControl.DistanceHaze, 0.3f), (ZfxControl.Contrast, 0.2f))
            {
                Sky = SkyScene.At(16f, 1.75f)
            },
            new ZfxPreset("Last Light", "The sun sits on the horizon. Leaves burn gold and the ground is striped with shadow.",
                (ZfxControl.SunLight, 0.75f), (ZfxControl.SkyLight, 0.55f), (ZfxControl.WorldShadows, 0.9f), (ZfxControl.CloudShadows, 0f), (ZfxControl.LeafGlow, 1f),
                (ZfxControl.Fog, 0.2f), (ZfxControl.FogHeight, 5f), (ZfxControl.FogSkyColor, 0.5f), (ZfxControl.DistanceHaze, 0.12f), (ZfxControl.SunRays, 0.8f), (ZfxControl.LiveRays, 0.8f), (ZfxControl.SunDust, 1.2f),
                (ZfxControl.Puddles, 0.1f), (ZfxControl.Bloom, 0.35f), (ZfxControl.BloomThreshold, 1.6f), (ZfxControl.BloomSpread, 0.6f), (ZfxControl.Contrast, 0.24f))
            {
                Sky = SkyScene.At(17f, 1f, haze: 1.2f)
            },
            new ZfxPreset("Afterglow", "Just after sunset: violet sky, glowing cloud edges and the first stars.",
                (ZfxControl.SkyLight, 1f), (ZfxControl.Exposure, 0.2f), (ZfxControl.Bounce, 0.8f), (ZfxControl.WorldShadows, 0.5f), (ZfxControl.CloudShadows, 0f),
                (ZfxControl.Fog, 0.2f), (ZfxControl.FogHeight, 3f), (ZfxControl.FogSkyColor, 0.9f), (ZfxControl.DistanceHaze, 0.12f), (ZfxControl.Puddles, 0.45f), (ZfxControl.Reflections, 0.7f),
                (ZfxControl.Bloom, 0.4f), (ZfxControl.BloomThreshold, 1.4f), (ZfxControl.BloomSpread, 0.65f), (ZfxControl.EyeAdjustment, 0.5f), (ZfxControl.Contrast, 0.22f))
            {
                Sky = SkyScene.At(18.15f, 1f, MoonChoice.Crescent, stars: 1.3f)
            },
            new ZfxPreset("Full Moon", "Silver light through the branches, sharp moon shadows and a bright night sky.",
                (ZfxControl.SunLight, 0.8f), (ZfxControl.SkyLight, 0.6f), (ZfxControl.WorldShadows, 1f), (ZfxControl.CloudShadows, 0.3f),
                (ZfxControl.Fog, 0.3f), (ZfxControl.FogHeight, 3f), (ZfxControl.FogSkyColor, 0.6f), (ZfxControl.DistanceHaze, 0.15f), (ZfxControl.SunRays, 0.6f), (ZfxControl.LiveRays, 0.9f), (ZfxControl.SunDust, 0.4f),
                (ZfxControl.Puddles, 0.4f), (ZfxControl.Bloom, 0.4f), (ZfxControl.BloomThreshold, 1f), (ZfxControl.BloomSpread, 0.65f), (ZfxControl.EyeAdjustment, 0.75f), (ZfxControl.Contrast, 0.18f))
            {
                Sky = SkyScene.At(22.5f, 0.9f, MoonChoice.Full, stars: 1.2f)
            },
            new ZfxPreset("Milky Way", "No moon and no clouds: thousands of stars and the galaxy from one side to the other.",
                (ZfxControl.SkyLight, 0.5f), (ZfxControl.Bounce, 0.8f), (ZfxControl.WorldShadows, 0f), (ZfxControl.CloudShadows, 0f),
                (ZfxControl.Fog, 0.15f), (ZfxControl.FogHeight, 2f), (ZfxControl.DistanceHaze, 0.2f), (ZfxControl.Puddles, 0.5f), (ZfxControl.Reflections, 0.8f), (ZfxControl.Roughness, 0.1f),
                (ZfxControl.Bloom, 0.35f), (ZfxControl.BloomThreshold, 1f), (ZfxControl.BloomSpread, 0.6f), (ZfxControl.EyeAdjustment, 0.85f), (ZfxControl.Contrast, 0.14f))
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
