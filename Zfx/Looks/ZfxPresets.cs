// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Looks
{
    internal static class ZfxPresets
    {
        internal const string DefaultName = "Natural";

        private static readonly ZfxPreset[] all =
        {
            new ZfxPreset(DefaultName, "Gorilla Tag with real light: soft shadows, bounced colour and a clean picture."),
            new ZfxPreset("Clear View", "For ranked play: crisp, bright and easy to read, and the lightest on your PC.",
                (ZfxControl.LiveRays, 0f), (ZfxControl.Occlusion, 0f), (ZfxControl.Bounce, 0f), (ZfxControl.SkyLight, 0f), (ZfxControl.SunLight, 0f), (ZfxControl.SunShadows, 0f),
                (ZfxControl.Reflections, 0f), (ZfxControl.FloorGloss, 0f), (ZfxControl.Fog, 0f), (ZfxControl.SunRays, 0f), (ZfxControl.Bloom, 0f),
                (ZfxControl.Exposure, 0.18f), (ZfxControl.Contrast, 0.12f), (ZfxControl.Saturation, 0.08f), (ZfxControl.Vibrance, 0.25f), (ZfxControl.Filmic, 0f),
                (ZfxControl.ShadowTint, 0f), (ZfxControl.HighlightTint, 0f), (ZfxControl.Sharpen, 0.55f), (ZfxControl.Vignette, 0f)),
            new ZfxPreset("Cinematic", "Film contrast, deep shadows, sun shafts and a soft background behind the player.",
                (ZfxControl.LiveRays, 0.7f), (ZfxControl.Occlusion, 0.85f), (ZfxControl.Bounce, 0.9f), (ZfxControl.Radius, 4f), (ZfxControl.SkyLight, 0.45f), (ZfxControl.SunLight, 0.55f), (ZfxControl.SunShadows, 0.75f),
                (ZfxControl.Fog, 0.24f), (ZfxControl.SunRays, 0.8f), (ZfxControl.Bloom, 0.5f), (ZfxControl.BloomThreshold, 1.2f), (ZfxControl.BloomSpread, 0.72f),
                (ZfxControl.Exposure, -0.2f), (ZfxControl.Contrast, 0.18f), (ZfxControl.Saturation, -0.02f), (ZfxControl.Vibrance, 0.18f), (ZfxControl.Filmic, 0.85f), (ZfxControl.ShadowHue, 200f), (ZfxControl.ShadowTint, 0.3f),
                (ZfxControl.HighlightHue, 32f), (ZfxControl.HighlightTint, 0.25f), (ZfxControl.Vignette, 0.35f), (ZfxControl.Grain, 0.12f), (ZfxControl.FocusBlur, 0.28f), (ZfxControl.MotionBlur, 0.25f)),
            new ZfxPreset("Vivid Jungle", "Loud greens, blue air and colours that jump off the trees.",
                (ZfxControl.LiveRays, 0.5f), (ZfxControl.Occlusion, 0.6f), (ZfxControl.Bounce, 1f), (ZfxControl.SunLight, 0.45f), (ZfxControl.Bloom, 0.4f),
                (ZfxControl.Exposure, -0.02f), (ZfxControl.Contrast, 0.18f), (ZfxControl.Saturation, 0.2f), (ZfxControl.Vibrance, 0.45f), (ZfxControl.Filmic, 0.4f),
                (ZfxControl.ShadowHue, 190f), (ZfxControl.ShadowTint, 0.18f), (ZfxControl.HighlightHue, 52f), (ZfxControl.HighlightTint, 0.16f), (ZfxControl.Sharpen, 0.4f)),
            new ZfxPreset("Golden Hour", "Warm low sun, long shadows and glowing air.",
                (ZfxControl.LiveRays, 1f), (ZfxControl.Occlusion, 0.7f), (ZfxControl.Bounce, 1.1f), (ZfxControl.SkyLight, 0.5f), (ZfxControl.SunLight, 1f), (ZfxControl.SunShadows, 0.75f),
                (ZfxControl.Fog, 0.28f), (ZfxControl.SunRays, 1.1f), (ZfxControl.Bloom, 0.65f), (ZfxControl.BloomThreshold, 1.1f), (ZfxControl.BloomSpread, 0.75f),
                (ZfxControl.Exposure, -0.22f), (ZfxControl.Contrast, 0.14f), (ZfxControl.Temperature, 0.36f), (ZfxControl.Vibrance, 0.12f), (ZfxControl.Filmic, 0.6f),
                (ZfxControl.ShadowHue, 265f), (ZfxControl.ShadowTint, 0.28f), (ZfxControl.HighlightHue, 36f), (ZfxControl.HighlightTint, 0.4f), (ZfxControl.Vignette, 0.2f)),
            new ZfxPreset("Moonlit", "Cold blue night with bright lamps and stars that glow.",
                (ZfxControl.LiveRays, 0.5f), (ZfxControl.Occlusion, 0.8f), (ZfxControl.Bounce, 1f), (ZfxControl.SkyLight, 0.65f), (ZfxControl.SunLight, 0.35f), (ZfxControl.SunShadows, 0.6f),
                (ZfxControl.Fog, 0.22f), (ZfxControl.SunRays, 0.5f), (ZfxControl.Bloom, 0.8f), (ZfxControl.BloomThreshold, 0.9f), (ZfxControl.BloomSpread, 0.78f),
                (ZfxControl.Exposure, -0.45f), (ZfxControl.Contrast, 0.16f), (ZfxControl.Temperature, -0.28f), (ZfxControl.Vibrance, 0.25f), (ZfxControl.Filmic, 0.5f),
                (ZfxControl.ShadowHue, 225f), (ZfxControl.ShadowTint, 0.35f), (ZfxControl.HighlightHue, 190f), (ZfxControl.HighlightTint, 0.12f), (ZfxControl.Vignette, 0.25f)),
            new ZfxPreset("Rainforest", "Soaked ground, puddles that mirror the trees and low mist.",
                (ZfxControl.LiveRays, 0.6f), (ZfxControl.Occlusion, 0.75f), (ZfxControl.Bounce, 0.8f), (ZfxControl.SkyLight, 0.5f), (ZfxControl.SunLight, 0.15f), (ZfxControl.SunShadows, 0.3f),
                (ZfxControl.Reflections, 1f), (ZfxControl.FloorGloss, 0.35f), (ZfxControl.WallGloss, 0.12f), (ZfxControl.Puddles, 0.9f), (ZfxControl.Roughness, 0.22f),
                (ZfxControl.Fog, 0.45f), (ZfxControl.FogHeight, 9f), (ZfxControl.Bloom, 0.5f), (ZfxControl.BloomThreshold, 1.2f),
                (ZfxControl.Exposure, -0.3f), (ZfxControl.Contrast, 0.16f), (ZfxControl.Saturation, 0.05f), (ZfxControl.Vibrance, 0.3f), (ZfxControl.Temperature, -0.08f), (ZfxControl.Tint, -0.08f), (ZfxControl.Filmic, 0.55f),
                (ZfxControl.ShadowHue, 175f), (ZfxControl.ShadowTint, 0.25f), (ZfxControl.Sharpen, 0.4f)),
            new ZfxPreset("Neon Night", "Mirror floors, huge glow and magenta shadows.",
                (ZfxControl.LiveRays, 0.3f), (ZfxControl.Occlusion, 0.8f), (ZfxControl.Bounce, 1.8f), (ZfxControl.Radius, 5f), (ZfxControl.SkyLight, 0.6f),
                (ZfxControl.Reflections, 1.2f), (ZfxControl.FloorGloss, 0.8f), (ZfxControl.WallGloss, 0.25f), (ZfxControl.Roughness, 0.12f),
                (ZfxControl.Fog, 0.25f), (ZfxControl.Bloom, 1.3f), (ZfxControl.BloomThreshold, 0.75f), (ZfxControl.BloomSpread, 0.82f),
                (ZfxControl.Exposure, -0.5f), (ZfxControl.Contrast, 0.28f), (ZfxControl.Saturation, 0.22f), (ZfxControl.Vibrance, 0.4f), (ZfxControl.Tint, 0.12f), (ZfxControl.Filmic, 0.5f),
                (ZfxControl.ShadowHue, 285f), (ZfxControl.ShadowTint, 0.5f), (ZfxControl.HighlightHue, 185f), (ZfxControl.HighlightTint, 0.25f), (ZfxControl.Vignette, 0.25f), (ZfxControl.ColorFringe, 0.25f)),
            new ZfxPreset("Dream", "Soft focus glow with lifted pastel shadows.",
                (ZfxControl.LiveRays, 0.8f), (ZfxControl.Occlusion, 0.35f), (ZfxControl.Bounce, 1.2f), (ZfxControl.Fog, 0.35f), (ZfxControl.SunRays, 0.8f), (ZfxControl.Bloom, 1.1f), (ZfxControl.BloomThreshold, 0.45f), (ZfxControl.BloomSpread, 0.88f),
                (ZfxControl.Exposure, -0.1f), (ZfxControl.Contrast, -0.06f), (ZfxControl.Vibrance, 0.35f), (ZfxControl.Temperature, 0.08f), (ZfxControl.Tint, 0.1f), (ZfxControl.Fade, 0.55f),
                (ZfxControl.ShadowHue, 290f), (ZfxControl.ShadowTint, 0.4f), (ZfxControl.HighlightHue, 330f), (ZfxControl.HighlightTint, 0.15f), (ZfxControl.Sharpen, 0f), (ZfxControl.Vignette, 0f)),
            new ZfxPreset("Haunted", "Drained colour, thick fog and light that never quite arrives.",
                (ZfxControl.LiveRays, 0.45f), (ZfxControl.Occlusion, 1f), (ZfxControl.Bounce, 0.4f), (ZfxControl.Radius, 5f), (ZfxControl.SkyLight, 0.4f), (ZfxControl.SunLight, 0f), (ZfxControl.SunShadows, 0.6f),
                (ZfxControl.Puddles, 0.35f), (ZfxControl.Fog, 0.75f), (ZfxControl.FogHeight, 22f), (ZfxControl.FogSkyColor, 0.6f), (ZfxControl.Bloom, 0.45f),
                (ZfxControl.Exposure, -0.45f), (ZfxControl.Contrast, 0.2f), (ZfxControl.Saturation, -0.4f), (ZfxControl.Temperature, -0.15f), (ZfxControl.Tint, -0.12f), (ZfxControl.Filmic, 0.8f),
                (ZfxControl.ShadowHue, 160f), (ZfxControl.ShadowTint, 0.35f), (ZfxControl.Vignette, 0.6f), (ZfxControl.Grain, 0.4f)),
            new ZfxPreset("Comic Book", "Ink outlines and flat painted light.",
                (ZfxControl.LiveRays, 0f), (ZfxControl.Occlusion, 0.7f), (ZfxControl.Bounce, 0.3f), (ZfxControl.SunLight, 0.7f), (ZfxControl.SunShadows, 0.9f), (ZfxControl.Reflections, 0f), (ZfxControl.Fog, 0f), (ZfxControl.Bloom, 0f),
                (ZfxControl.Exposure, 0.15f), (ZfxControl.Contrast, 0.22f), (ZfxControl.Saturation, 0.3f), (ZfxControl.Vibrance, 0.3f), (ZfxControl.Filmic, 0f), (ZfxControl.Sharpen, 0.2f), (ZfxControl.Vignette, 0f),
                (ZfxControl.Outline, 0.95f), (ZfxControl.Posterize, 6f)),
            new ZfxPreset("Old Tape", "Faded blacks, grain and colour bleeding at the edges.",
                (ZfxControl.LiveRays, 0.25f), (ZfxControl.Occlusion, 0.4f), (ZfxControl.Bounce, 0.3f), (ZfxControl.Bloom, 0.6f), (ZfxControl.BloomThreshold, 1f), (ZfxControl.BloomSpread, 0.7f),
                (ZfxControl.Contrast, -0.05f), (ZfxControl.Saturation, -0.18f), (ZfxControl.Temperature, 0.18f), (ZfxControl.Filmic, 0.7f), (ZfxControl.Fade, 0.9f),
                (ZfxControl.ShadowHue, 195f), (ZfxControl.ShadowTint, 0.4f), (ZfxControl.HighlightHue, 45f), (ZfxControl.HighlightTint, 0.35f),
                (ZfxControl.Sharpen, 0f), (ZfxControl.Vignette, 0.45f), (ZfxControl.Grain, 0.75f), (ZfxControl.ColorFringe, 0.7f))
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
