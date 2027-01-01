// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.GameCamera.Framing;
using Zetori.GameCamera.Transitions;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal static class FramingPanel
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

        internal static void Draw(IPanelSurface panel)
        {
            DrawShape(panel);
            if (panel.Fold("Frame")) panel.Indented(() => DrawFrame(panel));
            if (panel.Fold("Guides")) panel.Indented(() => DrawGuides(panel));
            DrawBars(panel);
        }

        internal static void DrawShape(IPanelSurface panel)
        {
            Framing.Enabled.Value = panel.Toggle("Framing", Framing.Enabled.Value);
            panel.Hint(Framing.Enabled);
            var aspect = (FramingAspect)panel.Choice("Shape", (int)Framing.Aspect.Value, AspectNames);
            panel.Hint(Framing.Aspect);
            Framing.Aspect.Value = aspect;
            if (aspect == FramingAspect.Custom) DrawCustomShape(panel);
        }

        internal static void DrawBars(IPanelSurface panel)
        {
            Letterbox.Enabled.Value = panel.FoldToggle("Letterbox", Letterbox.Enabled.Value, out bool open);
            panel.Hint(Letterbox.Enabled);
            if (open) panel.Indented(() => DrawLetterbox(panel));
        }

        private static void DrawCustomShape(IPanelSurface panel)
        {
            SettingSliders.Stepped(panel, "Width", Framing.CustomWidth, 1f, 1f, "F0", string.Empty);
            SettingSliders.Stepped(panel, "Height", Framing.CustomHeight, 1f, 1f, "F0", string.Empty);
        }

        internal static void DrawFrame(IPanelSurface panel)
        {
            Framing.Mode.Value = (FramingMode)panel.Choice("Render", (int)Framing.Mode.Value, ModeNames);
            panel.Hint(Framing.Mode);
            SettingSliders.Stepped(panel, "Size", Framing.Scale, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(panel, "Across", Framing.OffsetX, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(panel, "Up", Framing.OffsetY, Percent, 1f, "F0", "%");
            panel.Button("Center Frame", CentreFrame);
            panel.Hint("Put the frame back in the middle at full size.");
            Framing.FollowSubject.Value = panel.Toggle("Follow Player", Framing.FollowSubject.Value);
            panel.Hint(Framing.FollowSubject);
            if (Framing.FollowSubject.Value) SettingSliders.Stepped(panel, "Follow Damping", Framing.FollowDamping, 1f, 0.05f, "F2", "s");
        }

        private static void CentreFrame()
        {
            Framing.Scale.Value = 1f;
            Framing.OffsetX.Value = 0f;
            Framing.OffsetY.Value = 0f;
        }

        internal static void DrawGuides(IPanelSurface panel)
        {
            Framing.Thirds.Value = panel.Toggle("Thirds", Framing.Thirds.Value);
            panel.Hint(Framing.Thirds);
            Framing.Centre.Value = panel.Toggle("Center Cross", Framing.Centre.Value);
            panel.Hint(Framing.Centre);
            Framing.SafeZone.Value = (SafeZonePreset)panel.Choice("Safe Zone", (int)Framing.SafeZone.Value, SafeZoneNames);
            panel.Hint(Framing.SafeZone);
            if (Framing.SafeZone.Value == SafeZonePreset.Custom) DrawInsets(panel);
            DrawColor(panel, "Guide Color", Framing.GuideColor);
            SettingSliders.Stepped(panel, "Guide Opacity", Framing.GuideOpacity, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(panel, "Darken Outside", Framing.Darkening, Percent, 1f, "F0", "%");
        }

        private static void DrawColor(IPanelSurface panel, string label, ConfigEntry<string> entry)
        {
            if (!CasterConfig.AdvancedMode.Value) return;
            panel.Label(label);
            HexColorControl.Draw(panel, entry);
        }

        private static void DrawInsets(IPanelSurface panel)
        {
            SettingSliders.Stepped(panel, "Top", Framing.SafeTop, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(panel, "Bottom", Framing.SafeBottom, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(panel, "Left", Framing.SafeLeft, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(panel, "Right", Framing.SafeRight, Percent, 1f, "F0", "%");
        }

        private static void DrawLetterbox(IPanelSurface panel)
        {
            var shape = (LetterboxShape)panel.Choice("Bars", (int)Letterbox.Shape.Value, ShapeNames);
            panel.Hint(Letterbox.Shape);
            Letterbox.Shape.Value = shape;
            if (shape == LetterboxShape.CustomRatio) SettingSliders.Stepped(panel, "Ratio", Letterbox.CustomRatio, 1f, 0.01f, "F2", ":1");
            if (shape == LetterboxShape.CustomThickness) SettingSliders.Stepped(panel, "Thickness", Letterbox.Thickness, Percent, 1f, "F0", "%");
            DrawColor(panel, "Bar Color", Letterbox.Color);
            SettingSliders.Stepped(panel, "Opacity", Letterbox.Opacity, Percent, 1f, "F0", "%");
            SettingSliders.Stepped(panel, "Open Time", Letterbox.Duration, 1f, 0.05f, "F2", "s");
            int easing = Math.Max(0, Array.IndexOf(Easings, Letterbox.Easing.Value));
            int chosen = panel.Choice("Motion", easing, EasingNames);
            panel.Hint(Letterbox.Easing);
            if (chosen != easing) Letterbox.Easing.Value = Easings[chosen];
        }
    }
}
