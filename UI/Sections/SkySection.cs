// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Previews;
using Zetori.Sky;
using Zetori.UI.InGame;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections
{
    internal sealed class SkySection
    {
        private const int TileColumns = 3;
        private const string ImportHint = "Add your own 360 degree panorama: a JPG or PNG twice as wide as it is tall. It is copied into the Skies folder.";

        private static readonly Thumbnail Unpictured = NoPicture;

        private static SkySettings Settings => CasterConfig.Sky;

        internal void Draw(IControlSurface surface)
        {
            surface.Label(Status());
            DrawModes(surface);
            if (surface is InGameSurface headset) DrawTiles(headset);
            DrawAdjustments(surface);
        }

        internal void DrawBeside(IControlSurface surface)
        {
            surface.Label(Status());
            DrawAdjustments(surface);
            ImportControls.Draw(surface, SkyLibrary.Importer, "Add Your Own Sky", ImportHint);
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

        private static void DrawModes(IControlSurface surface)
        {
            using (surface.Row())
            {
                surface.Button("Game Sky", () => Settings.Mode.Value = SkyMode.Game, Settings.Mode.Value != SkyMode.Game);
                surface.Hint("Go back to Gorilla Tag's own sky.");
                surface.Button("Day & Night", () => Settings.Mode.Value = SkyMode.DayAndNight, Settings.Mode.Value != SkyMode.DayAndNight);
                surface.Hint("A real sun that crosses the sky with the game's clock, then stars, a galaxy and some nights a moon.");
            }
        }

        private static void DrawTiles(InGameSurface surface)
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

        private static void DrawTile(InGameSurface surface, SkyEntry entry)
        {
            int first = surface.Count;
            surface.Tile(entry.Name, IsChosen(entry), ForestPhotos.Of(entry)?.Whole ?? Unpictured, () => SkyController.Choose(entry), true, true);
            surface.Hint(entry.Description);
            surface.Spot(first, entry);
        }

        private static void DrawAdjustments(IControlSurface surface)
        {
            Settings.MatchLight.Value = surface.Toggle("Match World Light", Settings.MatchLight.Value);
            surface.Hint(Settings.MatchLight);
            if (Settings.Mode.Value == SkyMode.DayAndNight) DrawClock(surface);
            if (surface.Fold("Appearance")) surface.Indented(() => DrawAppearance(surface));
            if (surface.Fold("Movement")) surface.Indented(() => DrawMovement(surface));
        }

        private static void DrawClock(IControlSurface surface)
        {
            Settings.HoldTime.Value = surface.Toggle("Hold Time", Settings.HoldTime.Value);
            surface.Hint(Settings.HoldTime);
            RangeSlider.Draw(surface, "Hour", Settings.Hour, "F1", "h");
            EnumChoice.Draw(surface, "Moon", Settings.Moon);
        }

        private static void DrawAppearance(IControlSurface surface)
        {
            RangeSlider.Draw(surface, "Brightness", Settings.Brightness, "F2", "x");
            RangeSlider.Draw(surface, "Saturation", Settings.Saturation, "F2", "x");
            RangeSlider.Draw(surface, "Horizon Haze", Settings.Haze, "F2", "x");
            RangeSlider.Draw(surface, "Mountains", Settings.Mountains, "F2", "x");
            RangeSlider.Draw(surface, "Stars", Settings.Stars, "F2", "x");
            RangeSlider.Draw(surface, "Galaxy", Settings.Galaxy, "F2", "x");
            RangeSlider.Draw(surface, "Cloud Amount", Settings.Clouds, "F2", "x");
        }

        private static void DrawMovement(IControlSurface surface)
        {
            RangeSlider.Draw(surface, "Rotation", Settings.Rotation, "F0", "°");
            RangeSlider.Draw(surface, "Spin", Settings.Spin, "F1", "°/min");
            RangeSlider.Draw(surface, "Cloud Drift", Settings.CloudDrift, "F2", "x");
        }

        internal static bool IsChosen(SkyEntry entry) => Settings.Mode.Value == SkyMode.Chosen && Settings.Name.Value == entry.Name;

        internal static bool NoPicture(out Texture texture, out Rect uv, out float aspect)
        {
            texture = Texture2D.blackTexture;
            uv = default;
            aspect = 1f;
            return false;
        }
    }
}
