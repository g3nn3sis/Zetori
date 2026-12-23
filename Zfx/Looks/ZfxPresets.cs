// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Looks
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
                (ZfxControl.WorldShadows, 0f), (ZfxControl.CloudShadows, 0f), (ZfxControl.LeafGlow, 0f), (ZfxControl.SurfaceDetail, 0f), (ZfxControl.DistanceHaze, 0f), (ZfxControl.SunDust, 0f), (ZfxControl.EyeAdjustment, 0f),
                (ZfxControl.Reflections, 0f), (ZfxControl.FloorGloss, 0f), (ZfxControl.Fog, 0f), (ZfxControl.SunRays, 0f), (ZfxControl.Bloom, 0f),
                (ZfxControl.Exposure, 0.18f), (ZfxControl.Contrast, 0.12f), (ZfxControl.Saturation, 0.08f), (ZfxControl.Vibrance, 0.25f), (ZfxControl.Filmic, 0f),
                (ZfxControl.ShadowTint, 0f), (ZfxControl.HighlightTint, 0f), (ZfxControl.Sharpen, 0.55f), (ZfxControl.Vignette, 0f),
                (ZfxControl.Radius, 3f), (ZfxControl.WallGloss, 0f), (ZfxControl.Puddles, 0f), (ZfxControl.Roughness, 0.35f), (ZfxControl.FogHeight, 14f), (ZfxControl.FogSkyColor, 0.85f), (ZfxControl.BloomThreshold, 1.6f), (ZfxControl.BloomSpread, 0.6f), (ZfxControl.Tint, 0f), (ZfxControl.FocusBlur, 0f), (ZfxControl.MotionBlur, 0f))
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
