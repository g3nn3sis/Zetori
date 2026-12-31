// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.GameCamera.Vr;
using Zetori.Previews;
using Zetori.SavedLooks;
using Zetori.UI.InGame;
using Zetori.UI.Panels.Controls;
using Zetori.Zfx.Shaders;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.Panels
{
    internal static class ZfxShadersPanel
    {
        private const int CardColumns = 3;

        private static readonly ZfxGroup[] Groups = (ZfxGroup[])Enum.GetValues(typeof(ZfxGroup));
        private static readonly string[] PresetNames = ZfxPresets.All.Select(preset => preset.Name).ToArray();
        private static readonly ZfxControl[] QuickControls =
        {
            ZfxControl.Exposure, ZfxControl.Saturation, ZfxControl.Bloom, ZfxControl.Fog, ZfxControl.OwnLight, ZfxControl.LampLight, ZfxControl.LiveRays, ZfxControl.WorldShadows, ZfxControl.EyeAdjustment, ZfxControl.Reflections, ZfxControl.Puddles
        };

        private static ZfxSettings Settings => CasterConfig.Zfx;

        internal static void Draw(IPanelSurface panel)
        {
            DrawState(panel);
            if (panel is InGameSurface surface) DrawHeadset(surface);
            else DrawDesktop(panel);
        }

        internal static void DrawAdjustments(IPanelSurface panel)
        {
            DrawState(panel);
            DrawGroups(panel);
        }

        private static void DrawState(IPanelSurface panel)
        {
            DrawSwitch(panel, "ZFX Shaders", Settings.Enabled);
            if (ZfxController.HeadsetRests) panel.Label("Headset shows colour only to keep your frame rate");
            else if (ZfxController.HeadsetReducedTo is { } eyes) panel.Label($"Headset at {eyes} to keep your frame rate");
            if (ZfxController.WindowRests) panel.Label("Game window shows colour only to keep your frame rate");
            else if (ZfxController.WindowReducedTo is { } screen) panel.Label($"Game window at {screen} to keep your frame rate");
        }

        internal static string Summary() => Settings.Enabled.Value ? Settings.Preset.Value : "Off";

        private static void DrawDesktop(IPanelSurface panel)
        {
            int current = Array.IndexOf(PresetNames, Settings.Preset.Value);
            int chosen = panel.Choice("Preset", current, PresetNames);
            panel.Hint(current >= 0 ? ZfxPresets.All[current].Description : Settings.Preset.Description.Description);
            if (chosen != current && chosen >= 0) PresetPicker.Use(ZfxPresets.All[chosen]);
            DrawGroups(panel);
        }

        private static void DrawGroups(IPanelSurface panel)
        {
            DrawStrength(panel);
            if (panel.Fold("Quality")) panel.Indented(() => DrawQuality(panel));
            foreach (ZfxGroup group in Groups)
            {
                ZfxGroup shown = group;
                if (panel.Fold(shown.ToString())) panel.Indented(() => DrawGroup(panel, shown));
            }
            panel.Button("Restart From Preset", () => panel.Confirm("Restart From Preset", $"Every slider goes back to how {Settings.Preset.Value} had it. {UndoHelp.Where} brings your changes back.", UsePresetAgain), ZfxPresets.Find(Settings.Preset.Value) != null);
            panel.Hint("Put every slider back to how the picked preset had it.");
        }

        private static void DrawHeadset(InGameSurface surface)
        {
            IReadOnlyList<ZfxPreset> presets = ZfxPresets.All;
            for (int first = 0; first < presets.Count; first += CardColumns)
            {
                using (surface.Row())
                {
                    for (int i = first; i < first + CardColumns; i++)
                    {
                        if (i >= presets.Count)
                        {
                            surface.Spacer();
                            continue;
                        }
                        ZfxPreset preset = presets[i];
                        int tile = surface.Count;
                        surface.Tile(preset.Name, Settings.Enabled.Value && Settings.Preset.Value == preset.Name, ForestPhotos.Of(preset).Whole, () => PresetPicker.Use(preset), true, true);
                        surface.Hint(preset.Description);
                        surface.Spot(tile, preset);
                    }
                }
            }
            DrawStrength(surface);
            EnumChoice.Draw(surface, "Headset Quality", Settings.HeadsetQuality);
            if (surface.Fold("Quick Adjust"))
                foreach (ZfxControl control in QuickControls) DrawControl(surface, ZfxControls.Of(control));
            if (surface.Fold("Where And How")) DrawQuality(surface);
        }

        private static void DrawStrength(IPanelSurface panel)
        {
            Settings.Strength.Value = panel.Slider("Strength", Settings.Strength.Value, 0f, 1f, "P0");
            panel.Hint(Settings.Strength);
        }

        private static void DrawQuality(IPanelSurface panel)
        {
            DrawSwitch(panel, "Game Window", Settings.OnScreen);
            EnumChoice.Draw(panel, "Window Quality", Settings.ScreenQuality);
            if (VrCameraRig.HeadsetActive) DrawSwitch(panel, "Headset", Settings.InHeadset);
            if (VrCameraRig.HeadsetActive && panel is not InGameSurface) EnumChoice.Draw(panel, "Headset Quality", Settings.HeadsetQuality);
            DrawSwitch(panel, "Keep Frame Rate", Settings.KeepFrameRate);
            DrawSwitch(panel, "Smooth Edges", Settings.SmoothEdges);
            DrawSwitch(panel, "Steady Picture", Settings.SteadyPicture);
            DrawSwitch(panel, "Real Surfaces", Settings.RealSurfaces);
            DrawSwitch(panel, "Rain Wets The World", Settings.RainReacts);
        }

        private static void DrawGroup(IPanelSurface panel, ZfxGroup group)
        {
            foreach (ZfxControlInfo info in ZfxControls.All)
                if (info.Group == group) DrawControl(panel, info);
        }

        private static void DrawControl(IPanelSurface panel, ZfxControlInfo info)
        {
            ConfigEntry<float> entry = Settings.Of(info.Control);
            entry.Value = panel.Slider(info.Name, entry.Value, info.Minimum, info.Maximum, info.Format, info.Unit);
            panel.Hint(entry);
        }

        private static void DrawSwitch(IPanelSurface panel, string label, ConfigEntry<bool> entry)
        {
            entry.Value = panel.Toggle(label, entry.Value);
            panel.Hint(entry);
        }

        private static void UsePresetAgain()
        {
            if (ZfxPresets.Find(Settings.Preset.Value) is ZfxPreset preset) PresetPicker.Use(preset);
        }
    }
}
