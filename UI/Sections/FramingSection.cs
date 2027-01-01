// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.GameCamera.Framing;
using Zetori.GameCamera.Transitions;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections
{
    internal static class FramingSection
    {
        private const float Percent = 0.01f;

        private static readonly string[] AspectNames = { "Display", "16:9", "9:16", "4:5", "1:1", "21:9", "Custom" };
        private static readonly string[] ModeNames = { "Crop", "Native" };
        private static readonly string[] SafeZoneNames = { "Off", "TikTok", "Shorts", "Reels", "Custom" };
        private static readonly string[] ShapeNames = { "2.35:1", "2.39:1", "2.40:1", "Custom Ratio", "Custom Thickness" };

        private static readonly TransitionStyle[] Easings =
        {
            TransitionStyle.Cut, TransitionStyle.Linear, TransitionStyle.EaseIn, TransitionStyle.EaseOut,
            TransitionStyle.EaseInOut, TransitionStyle.Smooth
        };

        private static readonly string[] EasingNames = { "Instant", "Linear", "Ease In", "Ease Out", "Ease In Out", "Smooth" };

        private static FramingSettings Framing => CasterConfig.Framing;

        private static LetterboxSettings Letterbox => CasterConfig.Letterbox;

        internal static void Draw(IControlSurface surface)
        {
            DrawShape(surface);
            if (surface.Fold("Frame")) surface.Indented(() => DrawFrame(surface));
            if (surface.Fold("Guides")) surface.Indented(() => DrawGuides(surface));
            DrawBars(surface);
        }

        internal static void DrawShape(IControlSurface surface)
        {
            Framing.Enabled.Value = surface.Toggle("Framing", Framing.Enabled.Value);
            surface.Hint(Framing.Enabled);
            var aspect = (FramingAspect)surface.Choice("Shape", (int)Framing.Aspect.Value, AspectNames);
            surface.Hint(Framing.Aspect);
            Framing.Aspect.Value = aspect;
            if (aspect == FramingAspect.Custom) DrawCustomShape(surface);
        }

        internal static void DrawBars(IControlSurface surface)
        {
            Letterbox.Enabled.Value = surface.FoldToggle("Letterbox", Letterbox.Enabled.Value, out bool open);
            surface.Hint(Letterbox.Enabled);
            if (open) surface.Indented(() => DrawLetterbox(surface));
        }

        private static void DrawCustomShape(IControlSurface surface)
        {
            SettingSliders.Stepped(surface, "Width", Framing.CustomWidth, 1f, 1f, "F0", string.Empty);
            SettingSliders.Stepped(surface, "Height", Framing.CustomHeight, 1f, 1f, "F0", string.Empty);
        }

        internal static void DrawFrame(IControlSurface surface)
        {
            Framing.Mode.Value = (FramingMode)surface.Choice("Render", (int)Framing.Mode.Value, ModeNames);
            surface.Hint(Framing.Mode);
            SettingSliders.Stepped(surface, "Size", Framing.Scale, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(surface, "Across", Framing.OffsetX, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(surface, "Up", Framing.OffsetY, Percent, 1f, "F0", "%");
            surface.Button("Center Frame", CentreFrame);
            surface.Hint("Put the frame back in the middle at full size.");
            Framing.FollowSubject.Value = surface.Toggle("Follow Player", Framing.FollowSubject.Value);
            surface.Hint(Framing.FollowSubject);
            if (Framing.FollowSubject.Value) SettingSliders.Stepped(surface, "Follow Damping", Framing.FollowDamping, 1f, 0.05f, "F2", "s");
        }

        private static void CentreFrame()
        {
            Framing.Scale.Value = 1f;
            Framing.OffsetX.Value = 0f;
            Framing.OffsetY.Value = 0f;
        }

        internal static void DrawGuides(IControlSurface surface)
        {
            Framing.Thirds.Value = surface.Toggle("Thirds", Framing.Thirds.Value);
            surface.Hint(Framing.Thirds);
            Framing.Centre.Value = surface.Toggle("Center Cross", Framing.Centre.Value);
            surface.Hint(Framing.Centre);
            Framing.SafeZone.Value = (SafeZonePreset)surface.Choice("Safe Zone", (int)Framing.SafeZone.Value, SafeZoneNames);
            surface.Hint(Framing.SafeZone);
            if (Framing.SafeZone.Value == SafeZonePreset.Custom) DrawInsets(surface);
            DrawColor(surface, "Guide Color", Framing.GuideColor);
            SettingSliders.Stepped(surface, "Guide Opacity", Framing.GuideOpacity, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(surface, "Darken Outside", Framing.Darkening, Percent, 1f, "F0", "%");
        }

        private static void DrawColor(IControlSurface surface, string label, ConfigEntry<string> entry)
        {
            if (!CasterConfig.AdvancedMode.Value) return;
            surface.Label(label);
            HexColorControl.Draw(surface, entry);
        }

        private static void DrawInsets(IControlSurface surface)
        {
            SettingSliders.Stepped(surface, "Top", Framing.SafeTop, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(surface, "Bottom", Framing.SafeBottom, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(surface, "Left", Framing.SafeLeft, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(surface, "Right", Framing.SafeRight, Percent, 1f, "F0", "%");
        }

        private static void DrawLetterbox(IControlSurface surface)
        {
            var shape = (LetterboxShape)surface.Choice("Bars", (int)Letterbox.Shape.Value, ShapeNames);
            surface.Hint(Letterbox.Shape);
            Letterbox.Shape.Value = shape;
            if (shape == LetterboxShape.CustomRatio) SettingSliders.Stepped(surface, "Ratio", Letterbox.CustomRatio, 1f, 0.01f, "F2", ":1");
            if (shape == LetterboxShape.CustomThickness) SettingSliders.Stepped(surface, "Thickness", Letterbox.Thickness, Percent, 1f, "F0", "%");
            DrawColor(surface, "Bar Color", Letterbox.Color);
            SettingSliders.Stepped(surface, "Opacity", Letterbox.Opacity, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(surface, "Open Time", Letterbox.Duration, 1f, 0.05f, "F2", "s");
            int easing = Math.Max(0, Array.IndexOf(Easings, Letterbox.Easing.Value));
            int chosen = surface.Choice("Motion", easing, EasingNames);
            surface.Hint(Letterbox.Easing);
            if (chosen != easing) Letterbox.Easing.Value = Easings[chosen];
        }
    }
}
