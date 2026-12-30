// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Previews;
using Zetori.SavedLooks;
using Zetori.Sky;
using Zetori.UI.Panels;
using Zetori.World;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class LooksPage : AppPage
    {
        private const float NarrowestTile = 190, PhotoRatio = 9f / 16f, Gap = 12, AboutRoom = 46, TitleRoom = 30;
        private static readonly SkyMoment[] Moments = { SkyMoment.Morning, SkyMoment.Day, SkyMoment.Evening, SkyMoment.Night };
        private static readonly Thumbnail Unpictured = SkyPanel.NoPicture;
        private readonly AppForm light, sky, time;
        private AppCanvas canvas = null!;

        internal LooksPage(AppContext context) : base(context)
        {
            light = context.Make("Light", ZfxShadersPanel.DrawBeside);
            sky = context.Make("Sky", context.Content.Sky.DrawBeside);
            time = context.Make("Time", context.Content.World.DrawTimeSettings);
        }

        internal override bool HasSide(AppView view) => view is AppView.Light or AppView.Sky;

        internal override bool ShowsScreen(AppView view) => HasSide(view);

        internal override void Actions(AppView view, List<AppAction> actions)
        {
            base.Actions(view, actions);
            if (view != AppView.SavedLooks) actions.Add(new AppAction("Save This Look", () => Context.Route.Open(AppView.SavedLooks)));
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            canvas.Space(4);
            switch (view)
            {
                case AppView.Light:
                    Gallery(ZfxPresets.All.Count, AboutRoom, DrawPreset);
                    break;
                case AppView.Sky:
                    Gallery(SkyLibrary.All.Count + 2, TitleRoom, DrawSky);
                    break;
                case AppView.Time:
                    canvas.Note(TimeManager.Describe());
                    canvas.Grid(Moments.Length, Moments.Length, TileHeight(Moments.Length, TitleRoom), Gap, DrawMoment);
                    DrawTimeSteps();
                    canvas.Form(time);
                    break;
                default:
                    base.Draw(canvas, view);
                    break;
            }
        }

        private void Gallery(int count, float captions, Action<int, Rect> draw)
        {
            int columns = Mathf.Max(2, Mathf.FloorToInt((canvas.Width + Gap) / (NarrowestTile + Gap)));
            canvas.Grid(count, columns, TileHeight(columns, captions), Gap, draw);
        }

        private float TileHeight(int columns, float captions) => Mathf.Floor((canvas.Width - Gap * (columns - 1)) / columns * PhotoRatio) + captions;

        private void DrawPreset(int index, Rect area)
        {
            ZfxPreset preset = ZfxPresets.All[index];
            bool chosen = CasterConfig.Zfx.Enabled.Value && CasterConfig.Zfx.Preset.Value == preset.Name;
            if (canvas.PhotoTile(area, ForestPhotos.Of(preset).Whole, preset.Name, FirstLine(preset.Description), chosen)) PresetPicker.Use(preset);
            if (canvas.Window.Over(area)) canvas.Window.Tip = preset.Description;
        }

        private static string FirstLine(string text)
        {
            int end = text.IndexOfAny(new[] { ':', '.', ',' });
            return end > 0 ? text.Substring(0, end) : text;
        }

        private void DrawSky(int index, Rect area)
        {
            SkySettings settings = CasterConfig.Sky;
            if (index == 0)
            {
                if (canvas.PhotoTile(area, ForestPhotos.OfLive(SkyMoment.Day).Whole, "Day & Night", string.Empty, settings.Mode.Value == SkyMode.DayAndNight)) settings.Mode.Value = SkyMode.DayAndNight;
                return;
            }
            if (index == 1)
            {
                if (canvas.PhotoTile(area, ForestPhotos.Of(SkyMoment.Day).Whole, "The Game's Sky", string.Empty, settings.Mode.Value == SkyMode.Game)) settings.Mode.Value = SkyMode.Game;
                return;
            }
            SkyEntry entry = SkyLibrary.All[index - 2];
            if (canvas.PhotoTile(area, ForestPhotos.Of(entry)?.Whole ?? Unpictured, entry.Name, string.Empty, SkyPanel.IsChosen(entry))) SkyController.Choose(entry);
            if (canvas.Window.Over(area)) canvas.Window.Tip = entry.Description;
        }

        private void DrawMoment(int index, Rect area)
        {
            SkyMoment moment = Moments[index];
            if (canvas.PhotoTile(area, ForestPhotos.Of(moment).Whole, moment.ToString(), string.Empty, WorldPanels.IsNow(moment))) TimeManager.Show(moment);
        }

        private void DrawTimeSteps()
        {
            Rect line = canvas.Take(canvas.Line + 8);
            line.height = canvas.Line;
            bool raining = TimeManager.TryReadEnvironment(out _, out bool wet) && wet;
            if (Next(ref line, "Earlier")) TimeManager.StepBack();
            if (Next(ref line, "Later")) TimeManager.StepForward();
            if (!Next(ref line, raining ? "Stop Rain" : "Start Rain")) return;
            if (raining) TimeManager.StopRain();
            else TimeManager.StartRain();
        }

        private bool Next(ref Rect line, string caption)
        {
            float width = canvas.ButtonWidth(caption);
            bool click = canvas.Button(new Rect(line.x, line.y, width, line.height), caption);
            line.xMin += width + 8;
            return click;
        }

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            Rect picture = canvas.Take(Mathf.Floor(canvas.Width * PhotoRatio) + 4);
            canvas.Window.Photo(new Rect(picture.x, picture.y + 2, picture.width, picture.height - 4), canvas.Window.ScreenPicture, canvas.Corner);
            canvas.Title(view == AppView.Sky ? SkyPanel.Summary() : ZfxShadersPanel.Summary());
            canvas.Note("Your game, live behind this window.");
            canvas.Form(view == AppView.Sky ? sky : light, rows: false);
        }
    }
}
