// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Shared;
using Zetori.UI.Panels.Controls;
using Zetori.World;
using UnityEngine;

namespace Zetori.UI.Panels
{
    internal sealed class WorldPanels
    {
        private const int TimePresetNameLength = 32;

        private static readonly HashSet<string> NonZones = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "none", "count", "all", "max", "unknown" };

        private readonly string[] zoneNames;
        private readonly Action[] zoneButtons;
        private Vector2 mapScroll;
        private Vector2 timePresetScroll;
        private string timePresetName = string.Empty;

        internal WorldPanels()
        {
            GTZone[] zones = ((GTZone[])Enum.GetValues(typeof(GTZone))).Distinct().Where(z => !NonZones.Contains(z.ToString())).ToArray();
            zoneNames = zones.Select(z => DisplayNames.Humanize(z.ToString())).ToArray();
            zoneButtons = new Action[zones.Length];
            for (int i = 0; i < zones.Length; i++)
            {
                GTZone zone = zones[i];
                zoneButtons[i] = () => LoadZone(zone);
            }
        }

        internal void DrawTime(IPanelSurface panel)
        {
            panel.Label(TimeManager.Describe());
            using (panel.Row())
            {
                panel.Button("-", TimeManager.StepBack);
                panel.Hint("Move the time of day back one step.");
                panel.Button("+", TimeManager.StepForward);
                panel.Hint("Move the time of day forward one step.");
            }
            using (panel.Row())
            {
                panel.Button("Morning", TimeManager.SetMorning);
                panel.Hint("Set the time of day to morning.");
                panel.Button("Day", TimeManager.SetDay);
                panel.Hint("Set the time of day to day.");
            }
            using (panel.Row())
            {
                panel.Button("Evening", TimeManager.SetEvening);
                panel.Hint("Set the time of day to evening.");
                panel.Button("Night", TimeManager.SetNight);
                panel.Hint("Set the time of day to night.");
            }
            using (panel.Row())
            {
                panel.Button("Start Rain", TimeManager.StartRain);
                panel.Hint("Make it rain.");
                panel.Button("Stop Rain", TimeManager.StopRain);
                panel.Hint("Stop the rain.");
            }
            bool stickTime = panel.Toggle("Stick Time", CasterConfig.StickTime.Value);
            panel.Hint(CasterConfig.StickTime);
            if (stickTime != CasterConfig.StickTime.Value) CasterConfig.StickTime.Value = stickTime;
            if (panel.Fold("Presets")) panel.Indented(() => DrawTimePresets(panel));
        }

        private void DrawTimePresets(IPanelSurface panel)
        {
            timePresetName = panel.TextField(timePresetName, TimePresetNameLength, Presets.Sanitize);
            panel.Hint("Type a name for the time preset to save.");
            string name = timePresetName.Trim();
            panel.Button("Save Time Preset", () => ConfirmSaveTimePreset(panel, name), name.Length > 0 && TimePresets.HasRoomFor(name));
            panel.Hint("Save the current time of day and rain under the name above.");
            if (name.Length > 0 && !TimePresets.HasRoomFor(name)) panel.Label("Your time presets are full. Delete one to save another.");
            ImportControls.Draw(panel, TimePresets.Importer, "Import Time Presets", "Pick a TimePresets.txt file, from Downloads by default, and add its time presets to yours.");
            IReadOnlyList<TimePreset> saved = TimePresets.Saved;
            if (saved.Count == 0)
            {
                panel.Label("No time presets saved.");
                return;
            }
            timePresetScroll = panel.ScrollArea(timePresetScroll, Panel.ListHeight, saved.Count, () =>
            {
                foreach (TimePreset preset in saved.ToArray())
                {
                    using (panel.Row())
                    {
                        panel.Button(preset.Raining ? $"{preset.Name} (Rain)" : preset.Name, () => TimePresets.Load(preset));
                        panel.Hint("Apply this time preset.");
                        panel.Button("x", () => panel.Confirm("Delete Time Preset", $"The time preset \"{preset.Name}\" is deleted for good. This can't be undone.", () => TimePresets.Delete(preset.Name)));
                        panel.Hint("Delete this time preset.");
                    }
                }
            });
        }

        private static void ConfirmSaveTimePreset(IPanelSurface panel, string name) => panel.ConfirmIf(
            TimePresets.Saved.Any(preset => preset.IsNamed(name)), "Replace Time Preset",
            $"The time preset \"{name}\" already exists and is replaced with the current time and rain. This can't be undone.", () => TimePresets.Save(name));

        internal void DrawMapLoader(IPanelSurface panel)
        {
            mapScroll = panel.ScrollArea(mapScroll, Panel.ListHeight, zoneButtons.Length, () =>
            {
                for (int i = 0; i < zoneButtons.Length; i++)
                {
                    panel.Button(zoneNames[i], zoneButtons[i]);
                    panel.Hint("Load this map.");
                }
            });
        }

        private static void LoadZone(GTZone zone)
        {
            try { ZoneManagement.SetActiveZone(zone); }
            catch (Exception e) { Log.Exception(e, $"Loading {zone} failed"); }
        }
    }
}
