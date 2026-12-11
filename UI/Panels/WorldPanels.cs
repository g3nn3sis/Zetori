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
            panel.HorizontalArea(() =>
            {
                panel.Button("-", TimeManager.StepBack);
                panel.Hint("Move the time of day back one step.");
                panel.Button("+", TimeManager.StepForward);
                panel.Hint("Move the time of day forward one step.");
            });
            panel.HorizontalArea(() =>
            {
                panel.Button("Morning", TimeManager.SetMorning);
                panel.Button("Day", TimeManager.SetDay);
            });
            panel.HorizontalArea(() =>
            {
                panel.Button("Evening", TimeManager.SetEvening);
                panel.Button("Night", TimeManager.SetNight);
            });
            panel.HorizontalArea(() =>
            {
                panel.Button("Start Rain", TimeManager.StartRain);
                panel.Button("Stop Rain", TimeManager.StopRain);
            });
            bool stickTime = panel.Toggle("Stick Time", CasterConfig.StickTime.Value);
            panel.Hint(CasterConfig.StickTime);
            if (stickTime != CasterConfig.StickTime.Value) CasterConfig.StickTime.Value = stickTime;
            DrawTimePresets(panel);
        }

        private void DrawTimePresets(IPanelSurface panel)
        {
            timePresetName = panel.TextField(timePresetName, TimePresetNameLength, Presets.Sanitize);
            string name = timePresetName.Trim();
            panel.Button("Save Time Preset", () => TimePresets.Save(name), name.Length > 0);
            panel.Hint("Save the current time of day and rain under the name above.");
            ImportControls.Draw(panel, TimePresets.Importer, "Import Time Presets", "Pick a TimePresets.txt file, from Downloads by default, and add its time presets to yours.");
            IReadOnlyList<TimePresets.TimePreset> saved = TimePresets.Saved;
            if (saved.Count == 0)
            {
                panel.Label("No time presets saved.");
                return;
            }
            timePresetScroll = panel.ScrollArea(timePresetScroll, Panel.ListHeight, saved.Count, () =>
            {
                foreach (TimePresets.TimePreset preset in saved.ToArray())
                {
                    panel.HorizontalArea(() =>
                    {
                        panel.Button(preset.Raining ? $"{preset.Name} (Rain)" : preset.Name, () => TimePresets.Load(preset));
                        panel.Button("x", () => TimePresets.Delete(preset.Name));
                    });
                }
            });
        }

        internal void DrawMapLoader(IPanelSurface panel)
        {
            mapScroll = panel.ScrollArea(mapScroll, Panel.ListHeight, zoneButtons.Length, () =>
            {
                for (int i = 0; i < zoneButtons.Length; i++)
                    panel.Button(zoneNames[i], zoneButtons[i]);
            });
        }

        private static void LoadZone(GTZone zone)
        {
            try { ZoneManagement.SetActiveZone(zone); }
            catch (Exception e) { Log.Exception(e, $"Loading {zone} failed"); }
        }
    }
}
