// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Looks
{
    internal static class ZfxControls
    {
        internal const int Count = (int)ZfxControl.Count;

        private static readonly ZfxControlInfo[] all =
        {
            Amount(ZfxControl.Occlusion, ZfxGroup.Light, "Ambient Shadows", 1f, 1f, "Ray-traced soft shadows where surfaces meet, under branches and around players."),
            Amount(ZfxControl.Bounce, ZfxGroup.Light, "Bounce Light", 0.55f, 2f, "Ray-traced light that picks up the colour of nearby surfaces and spills it onto others."),
            Amount(ZfxControl.MapLight, ZfxGroup.Light, "Map Light", 1f, 2f, "Sun and sky light that bounces around the whole map, so shade picks up colour from sunlit cliffs and snow and daylight reaches indoors. Works with Own Light. Never used in the headset."),
            new ZfxControlInfo(ZfxControl.Radius, ZfxGroup.Light, "Ray Length", 10f, 0.5f, 12f, "F1", " m", "How far the light rays travel. Longer reaches across a room, shorter keeps shadows tight."),
            Amount(ZfxControl.OwnLight, ZfxGroup.Light, "Own Light", 1f, 1f, "Replaces the light painted into the map with real sun, moon and sky light. Under roofs the map keeps its own, and so do maps whose light never changes, like City and Caves."),
            Amount(ZfxControl.LampLight, ZfxGroup.Light, "Lamp Light", 1f, 2f, "Light cast by fires, lamps, glowing things and lava players, with their own shadows, glints on wet and shiny surfaces and a glow in mist."),
            Amount(ZfxControl.LampColor, ZfxGroup.Light, "Lamp Color", 0.4f, 1f, "How strongly coloured lights, like fairy lights, tint what they shine on. Low is a soft glow, high is full colour."),
            Amount(ZfxControl.SkyLight, ZfxGroup.Light, "Sky Light", 0.3f, 1f, "How strongly the sky's colour lights the world, so the map matches the sky above it."),
            Amount(ZfxControl.SunLight, ZfxGroup.Light, "Sun Light", 0.75f, 2f, "How strongly the sun or moon lights the surfaces that face it."),
            Amount(ZfxControl.SunShadows, ZfxGroup.Light, "Sun Shadows", 0.6f, 1f, "Ray-traced shadows that players and props cast away from the sun or moon."),
            Amount(ZfxControl.WorldShadows, ZfxGroup.Light, "World Shadows", 0.95f, 1f, "Long, soft shadows that trees, roofs and rocks cast away from the sun or moon."),
            Amount(ZfxControl.CloudShadows, ZfxGroup.Light, "Cloud Shadows", 0.15f, 1f, "Shade from passing clouds that drifts across the map by day."),
            Amount(ZfxControl.LeafGlow, ZfxGroup.Light, "Leaf Glow", 1f, 2f, "Leaves and grass that light up when the sun shines through them. Never used on players."),
            Amount(ZfxControl.SurfaceDetail, ZfxGroup.Light, "Surface Detail", 0.5f, 1f, "Fine grain in bark, rock and ground that catches the light up close. Never used on players."),
            Amount(ZfxControl.Materials, ZfxGroup.Light, "Real Materials", 1f, 1.5f, "Real bumps, shine and fine detail on snow, rock, bark, planks and stone. Needs Real Surfaces. Never used on players or in the headset."),
            Amount(ZfxControl.SnowSparkle, ZfxGroup.Light, "Snow Sparkle", 0.8f, 1.5f, "Clean, bright snow with ice crystals that glitter in the sun or moon. Never used on players."),
            Amount(ZfxControl.Reflections, ZfxGroup.Reflections, "Reflections", 0.5f, 1.5f, "Strength of ray-traced reflections on glossy and wet surfaces."),
            Amount(ZfxControl.FloorGloss, ZfxGroup.Reflections, "Floor Gloss", 0.12f, 1f, "How polished the ground and platforms are."),
            Amount(ZfxControl.WallGloss, ZfxGroup.Reflections, "Wall Gloss", 0.05f, 1f, "How polished walls and tree trunks are."),
            Amount(ZfxControl.Puddles, ZfxGroup.Reflections, "Puddles", 0.06f, 1f, "Standing water on flat ground, with a wet sheen on everything else. Rain in the game adds to this by itself."),
            Amount(ZfxControl.Roughness, ZfxGroup.Reflections, "Roughness", 0.25f, 1f, "Low reflects like a mirror, high spreads reflections into a soft sheen."),
            Amount(ZfxControl.Fog, ZfxGroup.Atmosphere, "Mist", 0.2f, 1f, "Mist that thickens with distance."),
            new ZfxControlInfo(ZfxControl.FogHeight, ZfxGroup.Atmosphere, "Mist Height", 5f, 1f, 60f, "F0", " m", "How high the mist reaches. Low keeps it on the ground."),
            Amount(ZfxControl.FogSkyColor, ZfxGroup.Atmosphere, "Mist Sky Color", 0.6f, 1f, "How much the mist takes its colour from the sky behind it."),
            Amount(ZfxControl.SunRays, ZfxGroup.Atmosphere, "Sun Rays", 0.7f, 2f, "Shafts of light around the sun or moon where trees and players block it."),
            Amount(ZfxControl.LiveRays, ZfxGroup.Atmosphere, "Live Rays", 0.8f, 2f, "Drifting shafts of sun or moon light through trees and mist, even when you look away from them."),
            Amount(ZfxControl.DistanceHaze, ZfxGroup.Atmosphere, "Distance Haze", 0.15f, 1f, "Air that takes on the sky's colour the further away you look."),
            Amount(ZfxControl.SunDust, ZfxGroup.Atmosphere, "Sun Dust", 1f, 2f, "Specks of dust that drift and sparkle in the sunlight near you."),
            Amount(ZfxControl.RoomAir, ZfxGroup.Atmosphere, "Room Air", 0.5f, 1.5f, "Faint air in caves, rooms and the city that takes the colour of the light around it, so they gain depth and coloured lights hang in the air."),
            Amount(ZfxControl.Bloom, ZfxGroup.Glow, "Bloom", 0.45f, 2f, "Glow around bright things."),
            new ZfxControlInfo(ZfxControl.BloomThreshold, ZfxGroup.Glow, "Bloom Threshold", 2.65f, 0f, 6f, "F2", string.Empty, "How bright something must be before it glows. Lower makes more of the picture glow."),
            Amount(ZfxControl.BloomSpread, ZfxGroup.Glow, "Bloom Spread", 0.5f, 0.95f, "Low is a tight glow, high spreads it softly across the view."),
            new ZfxControlInfo(ZfxControl.Exposure, ZfxGroup.Color, "Exposure", -0.05f, -2f, 2f, "F2", " EV", "Brightens or darkens the whole picture."),
            Amount(ZfxControl.EyeAdjustment, ZfxGroup.Color, "Eye Adjustment", 0.35f, 1f, "Brightens dark places and calms bright ones, the way eyes get used to the light."),
            Signed(ZfxControl.Contrast, ZfxGroup.Color, "Contrast", 0.14f, "Difference between dark and bright areas."),
            Amount(ZfxControl.Clarity, ZfxGroup.Color, "Clarity", 0.4f, 1.5f, "Brings out the shape and texture of surfaces without halos around edges. Never used in the headset."),
            Signed(ZfxControl.Saturation, ZfxGroup.Color, "Saturation", 0.05f, "Strength of every colour. All the way down is black and white."),
            Signed(ZfxControl.Vibrance, ZfxGroup.Color, "Vibrance", 0.12f, "Strengthens muted colours while leaving strong ones alone."),
            Signed(ZfxControl.Temperature, ZfxGroup.Color, "Temperature", 0f, "Cool blue to warm orange."),
            Signed(ZfxControl.Tint, ZfxGroup.Color, "Tint", 0f, "Green to magenta."),
            Amount(ZfxControl.Filmic, ZfxGroup.Tones, "Filmic Curve", 0.9f, 1f, "Rolls off highlights and deepens shadows the way film does."),
            Amount(ZfxControl.Fade, ZfxGroup.Tones, "Faded Blacks", 0f, 1f, "Lifts the darkest areas for a washed, printed look."),
            new ZfxControlInfo(ZfxControl.ShadowHue, ZfxGroup.Tones, "Shadow Hue", 220f, 0f, 360f, "F0", "°", "Colour pushed into dark areas."),
            Amount(ZfxControl.ShadowTint, ZfxGroup.Tones, "Shadow Tint", 0.06f, 1f, "How much of the shadow colour is used."),
            new ZfxControlInfo(ZfxControl.HighlightHue, ZfxGroup.Tones, "Highlight Hue", 40f, 0f, 360f, "F0", "°", "Colour pushed into bright areas."),
            Amount(ZfxControl.HighlightTint, ZfxGroup.Tones, "Highlight Tint", 0.05f, 1f, "How much of the highlight colour is used."),
            Amount(ZfxControl.Sharpen, ZfxGroup.Lens, "Sharpen", 0.4f, 1f, "Crisper edges and textures."),
            Amount(ZfxControl.Vignette, ZfxGroup.Lens, "Vignette", 0.2f, 1f, "Darkens the corners of the game window. Never used in the headset."),
            Amount(ZfxControl.Grain, ZfxGroup.Lens, "Film Grain", 0f, 1f, "Fine moving film grain."),
            Amount(ZfxControl.ColorFringe, ZfxGroup.Lens, "Color Fringe", 0f, 1f, "Splits colours slightly toward the edges like an old lens. Never used in the headset."),
            Amount(ZfxControl.FocusBlur, ZfxGroup.Lens, "Depth Of Field", 0.03f, 1f, "Blurs what is nearer or further than the focus: the player while the camera orbits them, or what is in the middle of the view in every other mode. Never used in the headset."),
            Amount(ZfxControl.MotionBlur, ZfxGroup.Lens, "Motion Blur", 0.25f, 1f, "Smears the picture along camera movement. Never used in the headset."),
            Amount(ZfxControl.Outline, ZfxGroup.Style, "Ink Outlines", 0f, 1f, "Draws dark lines around shapes."),
            new ZfxControlInfo(ZfxControl.Posterize, ZfxGroup.Style, "Paint Steps", 0f, 0f, 16f, "F0", string.Empty, "Paints light in flat steps like a comic. 0 turns it off, fewer steps look flatter.")
        };

        internal static IReadOnlyList<ZfxControlInfo> All => all;

        internal static ZfxControlInfo Of(ZfxControl control) => all[(int)control];

        private static ZfxControlInfo Amount(ZfxControl control, ZfxGroup group, string name, float value, float maximum, string description) =>
            new ZfxControlInfo(control, group, name, value, 0f, maximum, "F2", string.Empty, description);

        private static ZfxControlInfo Signed(ZfxControl control, ZfxGroup group, string name, float value, string description) =>
            new ZfxControlInfo(control, group, name, value, -1f, 1f, "F2", string.Empty, description);
    }
}
