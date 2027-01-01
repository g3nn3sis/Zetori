// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Previews;
using Zetori.Shared;
using Zetori.Sky;
using Zetori.UI.Icons;
using Zetori.UI.InGame;
using Zetori.UI.Sections.Controls;
using Zetori.World;
using UnityEngine;

namespace Zetori.UI.Sections
{
    internal sealed class WorldSections
    {
        private const int TimePresetNameLength = 32;

        private static readonly HashSet<string> NonZones = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "none", "count", "all", "max", "unknown" };

        private static readonly SkyMoment[] Moments = { SkyMoment.Morning, SkyMoment.Day, SkyMoment.Evening, SkyMoment.Night };
        private const int MapColumns = 3;

        private readonly GTZone[] shownZones;
        private readonly string[] zoneNames;
        private readonly IconGlyph[] zoneIcons;
        private readonly Action[] zoneButtons;
        private Vector2 timePresetScroll;
        private string timePresetName = string.Empty;

        internal WorldSections()
        {
            GTZone[] zones = ((GTZone[])Enum.GetValues(typeof(GTZone))).Distinct().Where(z => !NonZones.Contains(z.ToString())).ToArray();
            shownZones = zones;
            zoneNames = zones.Select(z => DisplayNames.Humanize(z.ToString())).ToArray();
            zoneIcons = Array.ConvertAll(zones, ZoneIcons.Of);
            zoneButtons = new Action[zones.Length];
            for (int i = 0; i < zones.Length; i++)
            {
                GTZone zone = zones[i];
                zoneButtons[i] = () => LoadZone(zone);
            }
        }

        internal void DrawTime(IControlSurface surface)
        {
            surface.Label(TimeManager.Describe());
            if (surface is InGameSurface headset) DrawTimePictures(headset);
            DrawTimeSettings(surface);
        }

        internal void DrawTimeSettings(IControlSurface surface)
        {
            bool stickTime = surface.Toggle("Stick Time", CasterConfig.StickTime.Value);
            surface.Hint(CasterConfig.StickTime);
            if (stickTime != CasterConfig.StickTime.Value) CasterConfig.StickTime.Value = stickTime;
            if (surface.Fold("Presets")) surface.Indented(() => DrawTimePresets(surface));
        }

        private static void DrawTimePictures(InGameSurface surface)
        {
            using (surface.Row())
            {
                foreach (SkyMoment moment in Moments)
                {
                    SkyMoment shown = moment;
                    int first = surface.Count;
                    surface.Tile(shown.ToString(), IsNow(shown), ForestPhotos.Of(shown).Whole, () => TimeManager.Show(shown), true, true);
                    surface.Hint($"Set the time of day to {shown.ToString().ToLowerInvariant()}.");
                    surface.Spot(first, shown);
                }
            }
            using (surface.Row())
            {
                surface.Action("Earlier", (int)IconGlyph.Clock, TimeManager.StepBack);
                surface.Hint("Move the time of day back one step.");
                surface.Action("Later", (int)IconGlyph.Stopwatch, TimeManager.StepForward);
                surface.Hint("Move the time of day forward one step.");
                bool raining = TimeManager.TryReadEnvironment(out _, out bool wet) && wet;
                surface.Action(raining ? "Stop Rain" : "Rain", (int)IconGlyph.Cloud, raining ? TimeManager.StopRain : TimeManager.StartRain, raining);
                surface.Hint("Start or stop the rain.");
            }
        }

        internal static bool IsNow(SkyMoment moment) => TimeManager.TryReadEnvironment(out int slot, out _) && SkyMoments.At(slot) == moment;

        private void DrawTimePresets(IControlSurface surface)
        {
            timePresetName = surface.TextField(timePresetName, TimePresetNameLength, Presets.Typed);
            surface.Hint("Type a name for the time preset to save.");
            string name = timePresetName.Trim();
            surface.Button("Save Time Preset", () => ConfirmSaveTimePreset(surface, name), name.Length > 0 && TimePresets.HasRoomFor(name));
            surface.Hint("Save the current time of day and rain under the name above.");
            if (name.Length > 0 && !TimePresets.HasRoomFor(name)) surface.Label("Your time presets are full. Delete one to save another.");
            ImportControls.Draw(surface, TimePresets.Importer, "Import Time Presets", "Pick a TimePresets.txt file, from Downloads by default, and add its time presets to yours.");
            IReadOnlyList<TimePreset> saved = TimePresets.Saved;
            if (saved.Count == 0)
            {
                surface.Label("No time presets saved.");
                return;
            }
            timePresetScroll = surface.ScrollArea(timePresetScroll, DesktopSurface.ListHeight, saved.Count, () =>
            {
                foreach (TimePreset preset in saved.ToArray())
                {
                    using (surface.Row())
                    {
                        surface.Button(preset.Raining ? $"{preset.Name} (Rain)" : preset.Name, () => TimePresets.Load(preset));
                        surface.Hint("Apply this time preset.");
                        surface.Button("x", () => surface.Confirm("Delete Time Preset", $"The time preset \"{preset.Name}\" is deleted for good. This can't be undone.", () => TimePresets.Delete(preset.Name)));
                        surface.Hint("Delete this time preset.");
                    }
                }
            });
        }

        private static void ConfirmSaveTimePreset(IControlSurface surface, string name) => surface.ConfirmIf(
            TimePresets.Saved.Any(preset => preset.IsNamed(name)), "Replace Time Preset",
            $"The time preset \"{name}\" already exists and is replaced with the current time and rain. This can't be undone.", () => TimePresets.Save(name));

        internal IReadOnlyList<string> MapNames => zoneNames;

        internal IconGlyph MapIcon(int index) => zoneIcons[index];

        internal bool InMap(int index) => ZoneManagement.instance != null && ZoneManagement.IsInZone(shownZones[index]);

        internal void LoadMap(int index) => LoadZone(shownZones[index]);

        internal void DrawMapLoader(IControlSurface surface)
        {
            if (surface is InGameSurface headset) DrawMapGrid(headset);
        }

        private void DrawMapGrid(InGameSurface surface)
        {
            for (int first = 0; first < zoneButtons.Length; first += MapColumns)
            {
                using (surface.Row())
                {
                    for (int i = first; i < first + MapColumns; i++)
                    {
                        if (i >= zoneButtons.Length)
                        {
                            surface.Spacer();
                            continue;
                        }
                        surface.Action(zoneNames[i], (int)zoneIcons[i], zoneButtons[i], ZoneManagement.IsInZone(shownZones[i]));
                        surface.Hint("Load this map.");
                    }
                }
            }
        }

        private static void LoadZone(GTZone zone)
        {
            try { ZoneManagement.SetActiveZone(zone); }
            catch (Exception e) { Log.Exception(e, $"Loading {zone} failed"); }
        }
    }
}
