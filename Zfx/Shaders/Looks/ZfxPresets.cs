// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Sky;

namespace Zetori.Zfx.Shaders.Looks
{
    internal static class ZfxPresets
    {
        internal const string DefaultName = Cozy;
        internal const string Cozy = "Cozy";
        internal const string Natural = "Natural";
        internal const string Classic = "Natural Classic";
        internal const string ClearView = "Clear View";

        private static readonly ZfxPreset[] all =
        {
            new ZfxPreset(Cozy, "The warm colours and soft light Gorilla Tag is painted in, with real sun, glowing lamps and crisp detail on top.", ClassicLook.Look,
                (ZfxControl.OwnLight, 0.45f), (ZfxControl.MapLight, 1f), (ZfxControl.LampLight, 1f), (ZfxControl.LampColor, 0.7f), (ZfxControl.Materials, 1f), (ZfxControl.SnowSparkle, 0.6f), (ZfxControl.RoomAir, 0.5f), (ZfxControl.Fog, 0.14f),
                (ZfxControl.BloomThreshold, 1.8f), (ZfxControl.Clarity, 0.6f), (ZfxControl.Exposure, 0.12f), (ZfxControl.Sharpen, 0.4f), (ZfxControl.Vignette, 0.3f), (ZfxControl.MotionBlur, 0.25f)),
            new ZfxPreset(Natural, "Gorilla Tag in real light: a bright sun, cool shade, dark nights, and lamps and fires that light what is near them."),
            new ZfxPreset(Classic, "Natural as it was before: the light painted into the map, with softer contrast and a cool tint.", ClassicLook.Look),
            new ZfxPreset(ClearView, "For ranked play: crisp, bright and easy to read, and the lightest on your PC.", ClassicLook.Look,
                (ZfxControl.Occlusion, 0f), (ZfxControl.Bounce, 0f), (ZfxControl.SkyLight, 0f), (ZfxControl.SunLight, 0f), (ZfxControl.SunShadows, 0f), (ZfxControl.WorldShadows, 0f), (ZfxControl.CloudShadows, 0f), (ZfxControl.LeafGlow, 0f), (ZfxControl.SurfaceDetail, 0f),
                (ZfxControl.Reflections, 0f), (ZfxControl.FloorGloss, 0f), (ZfxControl.WallGloss, 0f), (ZfxControl.Puddles, 0f), (ZfxControl.Fog, 0f), (ZfxControl.SunRays, 0f), (ZfxControl.LiveRays, 0f), (ZfxControl.DistanceHaze, 0f), (ZfxControl.SunDust, 0f), (ZfxControl.Bloom, 0f),
                (ZfxControl.Exposure, 0.18f), (ZfxControl.EyeAdjustment, 0f), (ZfxControl.Contrast, 0.2f), (ZfxControl.Filmic, 0f), (ZfxControl.ShadowTint, 0f), (ZfxControl.HighlightTint, 0f),
                (ZfxControl.Vignette, 0f), (ZfxControl.FocusBlur, 0f), (ZfxControl.MotionBlur, 0f)),
            new ZfxPreset("First Light", "The sun clears the treeline. The shade is still cold and blue, mist lies low and the treetops turn gold.",
                (ZfxControl.SkyLight, 1f), (ZfxControl.SunLight, 1.6f), (ZfxControl.Fog, 0.5f), (ZfxControl.FogHeight, 2.5f), (ZfxControl.FogSkyColor, 0.8f), (ZfxControl.LiveRays, 1.2f), (ZfxControl.Puddles, 0.1f), (ZfxControl.EyeAdjustment, 0.2f), (ZfxControl.Exposure, -0.3f))
            {
                Sky = SkyScene.At(7.2f, 0.9f, haze: 1.3f)
            },
            new ZfxPreset("Summer Noon", "The brightest hour: a high, hard sun, deep blue sky and tall white clouds that trail their shade across the map.",
                (ZfxControl.SunLight, 1.5f), (ZfxControl.SkyLight, 0.45f), (ZfxControl.CloudShadows, 0.75f), (ZfxControl.Fog, 0f), (ZfxControl.DistanceHaze, 0.08f), (ZfxControl.LiveRays, 0.2f), (ZfxControl.Puddles, 0f), (ZfxControl.EyeAdjustment, 0.1f), (ZfxControl.Exposure, 0.25f))
            {
                Sky = SkyScene.At(11.6f, 1.25f, haze: 0.7f)
            },
            new ZfxPreset("Morning Mist", "Fog between the trunks that fades them to white, with the sun breaking through in wide beams.",
                (ZfxControl.Fog, 0.6f), (ZfxControl.FogHeight, 9f), (ZfxControl.FogSkyColor, 0.7f), (ZfxControl.DistanceHaze, 0.35f), (ZfxControl.LiveRays, 2f), (ZfxControl.Exposure, 0.1f))
            {
                Sky = SkyScene.At(9.3f, 1f, haze: 1.8f)
            },
            new ZfxPreset("After The Rain", "Clouds break up over dark, soaked ground. Puddles hold the sky and the air is washed clean.",
                (ZfxControl.SunLight, 0.5f), (ZfxControl.CloudShadows, 0.6f), (ZfxControl.Reflections, 1.1f), (ZfxControl.FloorGloss, 0.4f), (ZfxControl.WallGloss, 0.2f), (ZfxControl.Puddles, 0.9f), (ZfxControl.Roughness, 0.1f), (ZfxControl.Fog, 0.1f), (ZfxControl.FogHeight, 2f), (ZfxControl.EyeAdjustment, 0.15f), (ZfxControl.Exposure, -0.35f))
            {
                Sky = SkyScene.At(15.2f, 1.75f)
            },
            new ZfxPreset("Last Light", "The sun sits on the horizon. Cliffs and trunks burn amber while the forest floor cools to blue.",
                (ZfxControl.SunLight, 2f), (ZfxControl.SkyLight, 0.9f), (ZfxControl.LiveRays, 1.4f), (ZfxControl.EyeAdjustment, 0.2f), (ZfxControl.Exposure, -0.2f))
            {
                Sky = SkyScene.At(17.6f, 1f, haze: 1.2f)
            },
            new ZfxPreset("Afterglow", "Just after sunset: violet light on the snow, glowing cloud edges and the first stars.",
                (ZfxControl.SkyLight, 1f), (ZfxControl.Puddles, 0.3f), (ZfxControl.Reflections, 0.6f), (ZfxControl.FogHeight, 3f), (ZfxControl.BloomThreshold, 1.4f), (ZfxControl.Exposure, 0.3f))
            {
                Sky = SkyScene.At(18.15f, 1f, MoonChoice.Crescent, stars: 1.3f)
            },
            new ZfxPreset("Full Moon", "Silver light through the branches, sharp moon shadows and a bright night sky.",
                (ZfxControl.SunLight, 2f), (ZfxControl.SkyLight, 0.6f), (ZfxControl.CloudShadows, 0.3f), (ZfxControl.Fog, 0.3f), (ZfxControl.FogHeight, 3f), (ZfxControl.Puddles, 0.2f), (ZfxControl.BloomThreshold, 1f), (ZfxControl.EyeAdjustment, 0.6f), (ZfxControl.Exposure, 0.25f))
            {
                Sky = SkyScene.At(22.5f, 0.9f, MoonChoice.Full, stars: 1.2f)
            },
            new ZfxPreset("Milky Way", "No moon and no clouds: dark ground under thousands of stars and the galaxy from one side to the other.",
                (ZfxControl.Puddles, 0.3f), (ZfxControl.Reflections, 0.7f), (ZfxControl.Fog, 0.1f), (ZfxControl.FogHeight, 2f), (ZfxControl.BloomThreshold, 1f), (ZfxControl.EyeAdjustment, 0.25f), (ZfxControl.Exposure, -0.3f))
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
