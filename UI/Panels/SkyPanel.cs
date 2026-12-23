// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.Sky;
using Zetori.UI.InGame;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal sealed class SkyPanel
    {
        private const int TileColumns = 3;
        private const string ImportHint = "Add your own 360 degree panorama: a JPG or PNG twice as wide as it is tall. It is copied into the Skies folder.";

        private static readonly Rect WholeImage = new Rect(0f, 0f, 1f, 1f);

        private readonly Dictionary<SkyEntry, Thumbnail> thumbnails = new Dictionary<SkyEntry, Thumbnail>();
        private readonly LookPresetControls looks = new LookPresetControls();
        private Vector2 scroll;
        private string[] names = Array.Empty<string>();

        private static SkySettings Settings => CasterConfig.Sky;

        internal void Draw(IPanelSurface panel)
        {
            panel.Label(Status());
            DrawModes(panel);
            if (panel is InGameSurface surface) DrawTiles(surface);
            else DrawList(panel);
            looks.Draw(panel);
            DrawAdjustments(panel);
        }

        internal static string Summary() => Settings.Mode.Value == SkyMode.Game ? "Game sky" : SkyController.Showing?.Name ?? "Loading";

        private static string Status()
        {
            if (Settings.Mode.Value == SkyMode.Game) return "Showing the game's own sky";
            if (SkyController.Loading) return "Loading sky...";
            return SkyController.Showing is SkyEntry entry ? $"Showing {entry.Name}" : "No sky loaded";
        }

        private static void DrawModes(IPanelSurface panel)
        {
            using (panel.Row())
            {
                panel.Button("Game Sky", () => Settings.Mode.Value = SkyMode.Game, Settings.Mode.Value != SkyMode.Game);
                panel.Hint("Go back to Gorilla Tag's own sky.");
                panel.Button("Day & Night", () => Settings.Mode.Value = SkyMode.DayAndNight, Settings.Mode.Value != SkyMode.DayAndNight);
                panel.Hint("Change the sky with the game's time of day: one for morning, day, evening and night.");
            }
        }

        private void DrawTiles(InGameSurface surface)
        {
            IReadOnlyList<SkyEntry> skies = SkyLibrary.All;
            for (int first = 0; first < skies.Count; first += TileColumns)
            {
                using (surface.Row())
                {
                    for (int i = first; i < first + TileColumns; i++)
                    {
                        if (i < skies.Count) DrawTile(surface, skies[i]);
                        else surface.Spacer();
                    }
                }
            }
        }

        private void DrawTile(InGameSurface surface, SkyEntry entry)
        {
            surface.Tile(entry.Name, IsChosen(entry), ThumbnailOf(entry), () => SkyController.Choose(entry), true);
            surface.Hint(entry.Description);
        }

        private void DrawList(IPanelSurface panel)
        {
            IReadOnlyList<SkyEntry> skies = SkyLibrary.All;
            scroll = panel.ScrollArea(scroll, Panel.ListHeight, skies.Count, () =>
            {
                foreach (SkyEntry entry in skies)
                {
                    panel.Button(entry.Name, () => SkyController.Choose(entry), !IsChosen(entry));
                    panel.Hint(entry.Description);
                }
            });
            ImportControls.Draw(panel, SkyLibrary.Importer, "Add Your Own Sky", ImportHint);
            if (panel.Fold("Day And Night Skies")) panel.Indented(() => DrawMoments(panel, skies));
        }

        private void DrawMoments(IPanelSurface panel, IReadOnlyList<SkyEntry> skies)
        {
            if (names.Length != skies.Count) names = skies.Select(sky => sky.Name).ToArray();
            DrawMoment(panel, "Morning", Settings.Morning);
            DrawMoment(panel, "Day", Settings.Day);
            DrawMoment(panel, "Evening", Settings.Evening);
            DrawMoment(panel, "Night", Settings.Night);
        }

        private void DrawMoment(IPanelSurface panel, string label, ConfigEntry<string> entry)
        {
            int current = Array.IndexOf(names, entry.Value);
            int chosen = panel.Choice(label, current, names);
            panel.Hint(entry);
            if (chosen != current && chosen >= 0) entry.Value = names[chosen];
        }

        private static void DrawAdjustments(IPanelSurface panel)
        {
            Settings.MatchLight.Value = panel.Toggle("Match World Light", Settings.MatchLight.Value);
            panel.Hint(Settings.MatchLight);
            if (panel.Fold("Appearance")) panel.Indented(() => DrawAppearance(panel));
            if (panel.Fold("Movement")) panel.Indented(() => DrawMovement(panel));
        }

        private static void DrawAppearance(IPanelSurface panel)
        {
            RangeSlider.Draw(panel, "Brightness", Settings.Brightness, "F2", "x");
            RangeSlider.Draw(panel, "Saturation", Settings.Saturation, "F2", "x");
            RangeSlider.Draw(panel, "Horizon Haze", Settings.Haze, "F2", "x");
            RangeSlider.Draw(panel, "Stars", Settings.Stars, "F2", "x");
        }

        private static void DrawMovement(IPanelSurface panel)
        {
            RangeSlider.Draw(panel, "Rotation", Settings.Rotation, "F0", "°");
            RangeSlider.Draw(panel, "Spin", Settings.Spin, "F1", "°/min");
            RangeSlider.Draw(panel, "Cloud Drift", Settings.CloudDrift, "F2", "x");
        }

        private static bool IsChosen(SkyEntry entry) => Settings.Mode.Value == SkyMode.Chosen && Settings.Name.Value == entry.Name;

        private Thumbnail ThumbnailOf(SkyEntry entry)
        {
            if (thumbnails.TryGetValue(entry, out Thumbnail? thumbnail)) return thumbnail;
            thumbnail = (out Texture texture, out Rect uv, out float aspect) =>
            {
                Texture2D? image = SkyThumbnails.Of(entry);
                texture = image != null ? image : Texture2D.grayTexture;
                uv = WholeImage;
                aspect = SkyThumbnails.Aspect;
                return image != null;
            };
            thumbnails[entry] = thumbnail;
            return thumbnail;
        }
    }
}
