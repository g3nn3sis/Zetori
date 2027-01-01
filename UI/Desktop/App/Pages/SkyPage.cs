// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Previews;
using Zetori.Sky;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Sections;
using Zetori.World;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class SkyPage : AppPage
    {
        private const float PhotoRatio = 9f / 16f, Gap = 10, TitleRoom = 30, StepGap = 6, PictureSide = 380;
        private const int OwnSkies = 2;
        private const string TimeMark = "times";
        private static readonly SkyMoment[] Moments = { SkyMoment.Morning, SkyMoment.Day, SkyMoment.Evening, SkyMoment.Night };
        private static readonly Thumbnail Unpictured = SkySection.NoPicture;
        private readonly PhotoStrip skies;
        private readonly Action<int, Rect> drawMoment;
        private readonly AppForm sky, time;
        private AppCanvas canvas = null!;

        internal SkyPage(AppContext context) : base(context)
        {
            sky = context.Make("Sky", context.Content.Sky.DrawBeside, AppView.Sky, SectionId.Sky);
            time = context.Make("Time", context.Content.World.DrawTimeSettings, AppView.Sky, SectionId.Time);
            skies = new PhotoStrip("Sky", DrawSky);
            drawMoment = DrawMoment;
        }

        internal override bool ShowsScreen(AppView view) => true;

        internal override bool HasSide(AppView view) => true;

        internal override float SideWidth(AppView view) => PictureSide;

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            skies.Draw(canvas, SkyLibrary.All.Count + OwnSkies, ChosenSky());
            canvas.Heading("Time Of Day");
            canvas.Mark(TimeMark, MarkStyle.Ring, canvas.TileRing);
            canvas.Grid(Moments.Length, Moments.Length, TileHeight(Moments.Length, TitleRoom), Gap, drawMoment);
            DrawTimeSteps();
            canvas.Form(time);
        }

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            canvas.Space(6);
            canvas.Screen();
            canvas.Heading("Adjust The Sky");
            canvas.Form(sky, rows: false);
        }

        private float TileHeight(int columns, float captions) => Mathf.Floor((canvas.Width - Gap * (columns - 1)) / columns * PhotoRatio) + captions;

        private static int ChosenSky()
        {
            if (CasterConfig.Sky.Mode.Value == SkyMode.DayAndNight) return 0;
            if (CasterConfig.Sky.Mode.Value == SkyMode.Game) return 1;
            for (int i = 0; i < SkyLibrary.All.Count; i++)
                if (SkySection.IsChosen(SkyLibrary.All[i])) return i + OwnSkies;
            return -1;
        }

        private void DrawSky(int index)
        {
            SkySettings settings = CasterConfig.Sky;
            if (index == 0)
            {
                if (skies.Cell("Day & Night", "A real sun that crosses the sky with the game's clock, then stars and a moon.", settings.Mode.Value == SkyMode.DayAndNight, ForestPhotos.OfLive(SkyMoment.Day).Whole)) settings.Mode.Value = SkyMode.DayAndNight;
                return;
            }
            if (index == 1)
            {
                if (skies.Cell("The Game's Sky", "Gorilla Tag's own sky.", settings.Mode.Value == SkyMode.Game, ForestPhotos.Of(SkyMoment.Day).Whole)) settings.Mode.Value = SkyMode.Game;
                return;
            }
            SkyEntry entry = SkyLibrary.All[index - OwnSkies];
            if (skies.Cell(entry.Name, entry.Description, SkySection.IsChosen(entry), ForestPhotos.Of(entry)?.Whole ?? Unpictured)) SkyController.Choose(entry);
        }

        private void DrawMoment(int index, Rect area)
        {
            SkyMoment moment = Moments[index];
            if (canvas.PhotoTile(area, ForestPhotos.Of(moment).Whole, moment.ToString(), string.Empty, WorldSections.IsNow(moment), TimeMark)) TimeManager.Show(moment);
        }

        private void DrawTimeSteps()
        {
            bool raining = TimeManager.TryReadEnvironment(out _, out bool wet) && wet;
            Rect line = canvas.Take(canvas.Line + 4);
            float width = (line.width - StepGap * 2) / 3;
            if (Step(line, 0, width, "Earlier")) TimeManager.StepBack();
            if (Step(line, 1, width, "Later")) TimeManager.StepForward();
            if (!Step(line, 2, width, raining ? "Stop Rain" : "Start Rain")) return;
            if (raining) TimeManager.StopRain();
            else TimeManager.StartRain();
        }

        private bool Step(Rect line, int index, float width, string caption) =>
            canvas.Button(new Rect(line.x + index * (width + StepGap), line.y, width, canvas.Line), caption);
    }
}
