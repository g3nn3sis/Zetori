// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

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
        private Vector2 scroll;

        private static SkySettings Settings => CasterConfig.Sky;

        internal void Draw(IPanelSurface panel)
        {
            panel.Label(Status());
            DrawModes(panel);
            if (panel is InGameSurface surface) DrawTiles(surface);
            else DrawList(panel);
            DrawAdjustments(panel);
        }

        internal static string Summary() => Settings.Mode.Value switch
        {
            SkyMode.Game => "Game sky",
            SkyMode.DayAndNight => "Day & Night",
            _ => SkyController.Showing?.Name ?? "Loading"
        };

        private static string Status()
        {
            if (Settings.Mode.Value == SkyMode.Game) return "Showing the game's own sky";
            if (Settings.Mode.Value == SkyMode.DayAndNight) return $"Day & Night: {SkyController.LiveStatus}";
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
                panel.Hint("A real sun that crosses the sky with the game's clock, then stars, a galaxy and some nights a moon.");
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
            int first = surface.Count;
            surface.Tile(entry.Name, IsChosen(entry), ThumbnailOf(entry), () => SkyController.Choose(entry), true, true);
            surface.Hint(entry.Description);
            surface.Spot(first, entry);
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
        }

        private static void DrawAdjustments(IPanelSurface panel)
        {
            Settings.MatchLight.Value = panel.Toggle("Match World Light", Settings.MatchLight.Value);
            panel.Hint(Settings.MatchLight);
            if (Settings.Mode.Value == SkyMode.DayAndNight) DrawClock(panel);
            if (panel.Fold("Appearance")) panel.Indented(() => DrawAppearance(panel));
            if (panel.Fold("Movement")) panel.Indented(() => DrawMovement(panel));
        }

        private static void DrawClock(IPanelSurface panel)
        {
            Settings.HoldTime.Value = panel.Toggle("Hold Time", Settings.HoldTime.Value);
            panel.Hint(Settings.HoldTime);
            RangeSlider.Draw(panel, "Hour", Settings.Hour, "F1", "h");
            EnumChoice.Draw(panel, "Moon", Settings.Moon);
        }

        private static void DrawAppearance(IPanelSurface panel)
        {
            RangeSlider.Draw(panel, "Brightness", Settings.Brightness, "F2", "x");
            RangeSlider.Draw(panel, "Saturation", Settings.Saturation, "F2", "x");
            RangeSlider.Draw(panel, "Horizon Haze", Settings.Haze, "F2", "x");
            RangeSlider.Draw(panel, "Stars", Settings.Stars, "F2", "x");
            RangeSlider.Draw(panel, "Galaxy", Settings.Galaxy, "F2", "x");
            RangeSlider.Draw(panel, "Cloud Amount", Settings.Clouds, "F2", "x");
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
