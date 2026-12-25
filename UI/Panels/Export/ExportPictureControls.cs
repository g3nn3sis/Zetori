// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Replay.Export;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels.Export
{
    internal static class ExportPictureControls
    {
        private const int KilobitsPerMegabit = 1000;
        private const float MinimumMegabits = 1f;
        private const float MaximumMegabits = 200f;

        private static readonly string[] Shapes = { "16:9", "9:16", "1:1", "4:5", "Custom" };
        private static readonly string[] Resolutions = { "720p", "1080p", "1440p", "4K" };
        private static readonly string[] FrameRates = { "24", "30", "60", "120" };
        private static readonly string[] Formats = { "H.264 MP4", "H.265 MP4", "PNG Sequence", "Transparent PNG" };
        private static readonly (string Label, RenderOptions Option, string Hint)[] Layers =
        {
            ("HUD", RenderOptions.Hud, "Draw the leaderboard and closest lava readout."),
            ("Nametags", RenderOptions.Nametags, "Draw player nametags."),
            ("Minimap", RenderOptions.Minimap, "Draw the minimap."),
            ("Scoreboard", RenderOptions.Scoreboard, "Draw the scoreboard."),
            ("Kill Feed", RenderOptions.BroadcastGraphics, "Draw the kill feed."),
            ("Letterbox", RenderOptions.Letterbox, "Draw your cinematic bars."),
            ("Framing", RenderOptions.Framing, "Apply your framing and its offsets."),
            ("ZFX", RenderOptions.Zfx, "Render ZFX the way it is set up now.")
        };

        private static bool customSize;

        private static ExportSettings Settings => CasterConfig.Export;

        internal static void Draw(IPanelSurface panel)
        {
            if (panel.Fold("Picture")) panel.Indented(() => DrawPicture(panel));
            if (!CasterConfig.AdvancedMode.Value) return;
            if (panel.Fold("Layers")) panel.Indented(() => DrawLayers(panel));
            if (panel.Fold("Encoding")) panel.Indented(() => DrawEncoding(panel));
            if (panel.Fold("Sound")) panel.Indented(() => DrawSound(panel));
        }

        private static void DrawPicture(IPanelSurface panel)
        {
            DrawSize(panel);
            int rate = Array.IndexOf(FrameRates, Settings.Fps.Value.ToString());
            int chosen = panel.Choice("Frame Rate", rate, FrameRates);
            panel.Hint(Settings.Fps);
            if (chosen != rate && chosen >= 0 && chosen < FrameRates.Length) Settings.Fps.Value = int.Parse(FrameRates[chosen]);
            if (CasterConfig.AdvancedMode.Value)
            {
                SettingSliders.Stepped(panel, "Supersampling", Settings.Supersampling, 1f, 0.25f, "F2", "x");
                SettingSliders.Whole(panel, "Motion Blur Samples", Settings.MotionBlur);
            }
            else if (!Settings.UseBitrate.Value) EnumChoice.Draw(panel, "Quality", Settings.Quality);
        }

        private static void DrawSize(IPanelSurface panel)
        {
            bool preset = ExportResolution.TryMatch(Settings.Width.Value, Settings.Height.Value, out ExportAspect aspect, out int tier) && !customSize;
            int shape = preset ? (int)aspect : Shapes.Length - 1;
            int chosenShape = panel.Choice("Shape", shape, Shapes);
            panel.Hint("The aspect ratio of the video.");
            if (chosenShape != shape)
            {
                customSize = chosenShape == Shapes.Length - 1;
                if (!customSize) Apply((ExportAspect)chosenShape, ExportResolution.Tiers.Contains(tier) ? tier : ExportResolution.Tiers[1]);
                return;
            }
            if (!preset)
            {
                DrawSide(panel, "Width", Settings.Width);
                DrawSide(panel, "Height", Settings.Height);
                return;
            }
            int size = IndexOfTier(tier);
            int chosenSize = panel.Choice("Resolution", size, Resolutions);
            panel.Hint("The size of the video.");
            if (chosenSize != size && chosenSize >= 0 && chosenSize < Resolutions.Length) Apply(aspect, ExportResolution.Tiers[chosenSize]);
        }

        private static int IndexOfTier(int tier)
        {
            for (int i = 0; i < ExportResolution.Tiers.Count; i++)
                if (ExportResolution.Tiers[i] == tier) return i;
            return 0;
        }

        private static void Apply(ExportAspect aspect, int tier) => (Settings.Width.Value, Settings.Height.Value) = ExportResolution.Size(aspect, tier);

        private static void DrawSide(IPanelSurface panel, string label, BepInEx.Configuration.ConfigEntry<int> side)
        {
            float value = panel.Slider(label, side.Value, RenderValidator.MinimumSize, RenderValidator.MaximumLongSide, "F0", "px", 2f);
            if (Mathf.RoundToInt(value) != side.Value) side.Value = Mathf.RoundToInt(value / 2f) * 2;
            panel.Hint(side);
        }

        private static void DrawLayers(IPanelSurface panel)
        {
            panel.Label("Only overlays that are switched on can be drawn.");
            foreach ((string label, RenderOptions option, string hint) in Layers)
            {
                bool shown = (Settings.Options.Value & option) != 0;
                if (panel.Toggle(label, shown) != shown) Settings.Options.Value ^= option;
                panel.Hint(hint);
            }
            if ((Settings.Options.Value & RenderOptions.Zfx) == 0) return;
            Settings.OverrideZfx.Value = panel.Toggle("Override ZFX Quality", Settings.OverrideZfx.Value);
            panel.Hint(Settings.OverrideZfx);
            if (Settings.OverrideZfx.Value) EnumChoice.Draw(panel, "ZFX Quality", Settings.ZfxQuality);
        }

        private static void DrawEncoding(IPanelSurface panel)
        {
            int format = (int)Settings.Format.Value;
            int chosen = panel.Choice("Format", format, Formats);
            panel.Hint(Settings.Format);
            if (chosen != format && chosen >= 0 && chosen < Formats.Length) Settings.Format.Value = (RenderFormat)chosen;
            if (Settings.Format.Value is RenderFormat.PngSequence or RenderFormat.TransparentPngSequence) return;
            Settings.UseBitrate.Value = panel.Toggle("Set Bitrate", Settings.UseBitrate.Value);
            panel.Hint(Settings.UseBitrate);
            if (Settings.UseBitrate.Value)
            {
                float megabits = panel.Slider("Bitrate", Settings.Kbps.Value / (float)KilobitsPerMegabit, MinimumMegabits, MaximumMegabits, "F0", "Mbps", 1f);
                Settings.Kbps.Value = Mathf.RoundToInt(megabits) * KilobitsPerMegabit;
                panel.Hint(Settings.Kbps);
            }
            else EnumChoice.Draw(panel, "Quality", Settings.Quality);
            EnumChoice.Draw(panel, "Encoder", Settings.Encoder);
        }

        private static void DrawSound(IPanelSurface panel)
        {
            Settings.Voices.Value = panel.Toggle("Voices", Settings.Voices.Value);
            panel.Hint(Settings.Voices);
            Settings.Effects.Value = panel.Toggle("Sound Effects", Settings.Effects.Value);
            panel.Hint(Settings.Effects);
            Settings.UseMixer.Value = panel.Toggle("Use Mixer Levels", Settings.UseMixer.Value);
            panel.Hint(Settings.UseMixer);
        }
    }
}
