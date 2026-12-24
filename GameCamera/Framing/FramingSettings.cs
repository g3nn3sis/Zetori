// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine.InputSystem;

namespace Zetori.GameCamera.Framing
{
    internal sealed class FramingSettings
    {
        internal const float MaximumFollowDamping = 2f;
        private const string Section = "Framing";

        internal FramingSettings(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", false, "Frame the picture for another shape, such as vertical video.");
            Aspect = config.Bind(Section, "Aspect", FramingAspect.Vertical, "Display, Widescreen 16:9, Vertical 9:16, Portrait 4:5, Square 1:1, Ultrawide 21:9 or Custom.");
            CustomWidth = Range(config, "Custom Width", 2f, 1f, 32f, "Width part of the Custom shape.");
            CustomHeight = Range(config, "Custom Height", 3f, 1f, 32f, "Height part of the Custom shape.");
            Mode = config.Bind(Section, "Mode", FramingMode.Crop, "Crop cuts the frame out of the game window's view. Native renders the camera at the frame's own shape.");
            Scale = Range(config, "Scale", 1f, FramingSolver.MinimumScale, 1f, "Size of the frame. Lower punches in.");
            OffsetX = Range(config, "Offset X", 0f, -1f, 1f, "Move the frame left or right.");
            OffsetY = Range(config, "Offset Y", 0f, -1f, 1f, "Move the frame down or up.");
            FollowSubject = config.Bind(Section, "Follow Subject", false, "Keep the watched player in the middle of the frame.");
            FollowDamping = Range(config, "Follow Damping", 0.35f, 0f, MaximumFollowDamping, "Seconds the frame takes to catch up with the player.");
            Thirds = config.Bind(Section, "Thirds Guides", false, "Rule of thirds lines over the frame.");
            Centre = config.Bind(Section, "Centre Guides", false, "A centre cross over the frame.");
            SafeZone = config.Bind(Section, "Safe Zone", SafeZonePreset.Off, "Area that stays clear of an app's buttons and captions: TikTok, Shorts, Reels or Custom. Approximate.");
            SafeTop = Range(config, "Safe Top", 0.1f, 0f, Framing.SafeZone.MaximumInset, "Custom safe zone: space kept at the top.");
            SafeBottom = Range(config, "Safe Bottom", 0.2f, 0f, Framing.SafeZone.MaximumInset, "Custom safe zone: space kept at the bottom.");
            SafeLeft = Range(config, "Safe Left", 0.05f, 0f, Framing.SafeZone.MaximumInset, "Custom safe zone: space kept on the left.");
            SafeRight = Range(config, "Safe Right", 0.1f, 0f, Framing.SafeZone.MaximumInset, "Custom safe zone: space kept on the right.");
            GuideColor = config.Bind(Section, "Guide Color", "FFFFFF", "Colour of the guides, as a hex code.");
            GuideOpacity = Range(config, "Guide Opacity", 0.6f, 0.1f, 1f, "How solid the guides are.");
            Darkening = Range(config, "Darkening", 0.75f, 0f, 1f, "How dark the picture outside the frame is.");
            ToggleKey = config.Bind(Section, "Toggle Key", Key.None, "Turn framing on or off.");
            GuideKey = config.Bind(Section, "Guides Key", Key.None, "Show or hide the thirds and centre guides.");
        }

        internal ConfigEntry<bool> Enabled { get; }

        internal ConfigEntry<FramingAspect> Aspect { get; }

        internal ConfigEntry<float> CustomWidth { get; }

        internal ConfigEntry<float> CustomHeight { get; }

        internal ConfigEntry<FramingMode> Mode { get; }

        internal ConfigEntry<float> Scale { get; }

        internal ConfigEntry<float> OffsetX { get; }

        internal ConfigEntry<float> OffsetY { get; }

        internal ConfigEntry<bool> FollowSubject { get; }

        internal ConfigEntry<float> FollowDamping { get; }

        internal ConfigEntry<bool> Thirds { get; }

        internal ConfigEntry<bool> Centre { get; }

        internal ConfigEntry<SafeZonePreset> SafeZone { get; }

        internal ConfigEntry<float> SafeTop { get; }

        internal ConfigEntry<float> SafeBottom { get; }

        internal ConfigEntry<float> SafeLeft { get; }

        internal ConfigEntry<float> SafeRight { get; }

        internal ConfigEntry<string> GuideColor { get; }

        internal ConfigEntry<float> GuideOpacity { get; }

        internal ConfigEntry<float> Darkening { get; }

        internal ConfigEntry<Key> ToggleKey { get; }

        internal ConfigEntry<Key> GuideKey { get; }

        internal SafeZone Inset =>
            Framing.SafeZone.For(SafeZone.Value, new SafeZone(SafeTop.Value, SafeBottom.Value, SafeLeft.Value, SafeRight.Value));

        internal float Ratio(float display) => AspectRatios.Of(Aspect.Value, display, CustomWidth.Value, CustomHeight.Value);

        private static ConfigEntry<float> Range(ConfigFile config, string key, float value, float minimum, float maximum, string description) =>
            config.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(minimum, maximum)));
    }
}
