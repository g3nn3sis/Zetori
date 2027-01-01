// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.GameCamera.Vr;
using Zetori.Previews;
using Zetori.SavedLooks;
using Zetori.UI.InGame;
using Zetori.UI.Sections.Controls;
using Zetori.Zfx.Shaders;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.Sections
{
    internal static class ZfxShadersSection
    {
        private const int CardColumns = 3;

        private static readonly ZfxGroup[] Groups = (ZfxGroup[])Enum.GetValues(typeof(ZfxGroup));
        private static readonly ZfxControl[] QuickControls =
        {
            ZfxControl.Exposure, ZfxControl.Saturation, ZfxControl.Bloom, ZfxControl.Fog, ZfxControl.OwnLight, ZfxControl.LampLight, ZfxControl.LiveRays, ZfxControl.WorldShadows, ZfxControl.EyeAdjustment, ZfxControl.Reflections, ZfxControl.Puddles
        };

        private static ZfxSettings Settings => CasterConfig.Zfx;

        internal static void Draw(IControlSurface surface)
        {
            DrawState(surface);
            if (surface is InGameSurface headset) DrawHeadset(headset);
        }

        internal static void DrawAdjustments(IControlSurface surface)
        {
            DrawState(surface);
            DrawGroups(surface);
        }

        private static void DrawState(IControlSurface surface)
        {
            DrawSwitch(surface, "ZFX Shaders", Settings.Enabled);
            if (ZfxController.HeadsetRests) surface.Label("Headset shows colour only to keep your frame rate");
            else if (ZfxController.HeadsetReducedTo is { } eyes) surface.Label($"Headset at {eyes} to keep your frame rate");
            if (ZfxController.WindowRests) surface.Label("Game window shows colour only to keep your frame rate");
            else if (ZfxController.WindowReducedTo is { } screen) surface.Label($"Game window at {screen} to keep your frame rate");
        }

        internal static string Summary() => Settings.Enabled.Value ? Settings.Preset.Value : "Off";

        private static void DrawGroups(IControlSurface surface)
        {
            DrawStrength(surface);
            if (surface.Fold("Quality")) surface.Indented(() => DrawQuality(surface));
            foreach (ZfxGroup group in Groups)
            {
                ZfxGroup shown = group;
                if (surface.Fold(shown.ToString())) surface.Indented(() => DrawGroup(surface, shown));
            }
            surface.Button("Restart From Preset", () => surface.Confirm("Restart From Preset", $"Every slider goes back to how {Settings.Preset.Value} had it. Undo in Settings brings your changes back.", UsePresetAgain), ZfxPresets.Find(Settings.Preset.Value) != null);
            surface.Hint("Put every slider back to how the picked preset had it.");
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

        private static void DrawStrength(IControlSurface surface)
        {
            Settings.Strength.Value = surface.Slider("Strength", Settings.Strength.Value, 0f, 1f, "P0");
            surface.Hint(Settings.Strength);
        }

        private static void DrawQuality(IControlSurface surface)
        {
            DrawSwitch(surface, "Game Window", Settings.OnScreen);
            EnumChoice.Draw(surface, "Window Quality", Settings.ScreenQuality);
            if (VrCameraRig.HeadsetActive) DrawSwitch(surface, "Headset", Settings.InHeadset);
            if (VrCameraRig.HeadsetActive && surface is not InGameSurface) EnumChoice.Draw(surface, "Headset Quality", Settings.HeadsetQuality);
            DrawSwitch(surface, "Keep Frame Rate", Settings.KeepFrameRate);
            DrawSwitch(surface, "Smooth Edges", Settings.SmoothEdges);
            DrawSwitch(surface, "Steady Picture", Settings.SteadyPicture);
            DrawSwitch(surface, "Real Surfaces", Settings.RealSurfaces);
            DrawSwitch(surface, "Rain Wets The World", Settings.RainReacts);
        }

        private static void DrawGroup(IControlSurface surface, ZfxGroup group)
        {
            foreach (ZfxControlInfo info in ZfxControls.All)
                if (info.Group == group) DrawControl(surface, info);
        }

        private static void DrawControl(IControlSurface surface, ZfxControlInfo info)
        {
            ConfigEntry<float> entry = Settings.Of(info.Control);
            entry.Value = surface.Slider(info.Name, entry.Value, info.Minimum, info.Maximum, info.Format, info.Unit);
            surface.Hint(entry);
        }

        private static void DrawSwitch(IControlSurface surface, string label, ConfigEntry<bool> entry)
        {
            entry.Value = surface.Toggle(label, entry.Value);
            surface.Hint(entry);
        }

        private static void UsePresetAgain()
        {
            if (ZfxPresets.Find(Settings.Preset.Value) is ZfxPreset preset) PresetPicker.Use(preset);
        }
    }
}
