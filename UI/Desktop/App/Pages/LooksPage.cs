// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Previews;
using Zetori.SavedLooks;
using Zetori.Sky;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Popups;
using Zetori.UI.Panels;
using Zetori.World;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class LooksPage : AppPage
    {
        private const float NarrowestTile = 190, PhotoRatio = 9f / 16f, Gap = 12, AboutRoom = 46, TitleRoom = 30;
        private const int NameLength = 24;
        private const float NameRoom = 240, LookTile = 34;
        private const string LookMark = "looks", SkyMark = "skies", TimeMark = "times";
        private static readonly SkyMoment[] Moments = { SkyMoment.Morning, SkyMoment.Day, SkyMoment.Evening, SkyMoment.Night };
        private static readonly Thumbnail Unpictured = SkyPanel.NoPicture;
        private readonly AppForm light, sky, time;
        private readonly EffectsView effects;
        private AppCanvas canvas = null!;
        private string lookName = string.Empty;

        internal LooksPage(AppContext context) : base(context)
        {
            light = context.Make("Light", ZfxShadersPanel.DrawBeside, AppView.Light, PanelId.Zfx);
            sky = context.Make("Sky", context.Content.Sky.DrawBeside, AppView.Sky, PanelId.Sky);
            effects = new EffectsView(context);
            time = context.Make("Time", context.Content.World.DrawTimeSettings, AppView.Time, PanelId.Time);
        }

        internal override bool HasSide(AppView view) => view is AppView.Light or AppView.Sky;

        internal override void Seek(AppForm form) => effects.Seek(form);

        internal override void Tick() => effects.Tick();

        internal override void Rest() => effects.Rest();

        public override void Dispose() => effects.Dispose();

        internal override bool ShowsScreen(AppView view) => HasSide(view);

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            canvas.Space(4);
            switch (view)
            {
                case AppView.Light:
                    DrawSaved();
                    canvas.Heading("Presets");
                    canvas.Mark(LookMark, MarkStyle.Ring, canvas.TileRing);
                    Gallery(ZfxPresets.All.Count, AboutRoom, DrawPreset);
                    break;
                case AppView.Sky:
                    canvas.Mark(SkyMark, MarkStyle.Ring, canvas.TileRing);
                    Gallery(SkyLibrary.All.Count + 2, TitleRoom, DrawSky);
                    break;
                case AppView.Time:
                    canvas.Note(TimeManager.Describe());
                    canvas.Mark(TimeMark, MarkStyle.Ring, canvas.TileRing);
                    canvas.Grid(Moments.Length, Moments.Length, TileHeight(Moments.Length, TitleRoom), Gap, DrawMoment);
                    DrawTimeSteps();
                    canvas.Form(time);
                    break;
                case AppView.Effects:
                    effects.Draw(canvas);
                    break;
                default:
                    base.Draw(canvas, view);
                    break;
            }
        }

        private void DrawSaved()
        {
            string[] saved = LookPresets.Names;
            canvas.Heading("Your Looks");
            Rect line = canvas.Take(canvas.Line);
            string name = lookName.Trim();
            bool known = saved.Contains(name, StringComparer.OrdinalIgnoreCase), allowed = LookPresets.IsAllowed(name);
            var field = new Rect(line.x, line.y, Mathf.Min(NameRoom, line.width * 0.5f), line.height);
            string caption = known ? "Update" : "Save This Look";
            bool save = canvas.Button(new Rect(field.xMax + 8, line.y, canvas.ButtonWidth(caption), line.height), caption, enabled: allowed);
            lookName = Presets.Sanitize(canvas.Window.Field(field, lookName, NameLength, "Name this look", out bool entered));
            if (allowed && (save || entered)) Save(name, known);
            if (saved.Length == 0)
            {
                canvas.Note("Saves your ZFX and sky settings together, so you can bring them back with one click.");
                return;
            }
            canvas.Space(4);
            canvas.Grid(saved.Length, Mathf.Max(2, Mathf.FloorToInt(canvas.Width / 170)), LookTile, 8, (index, area) => DrawLook(saved[index], area));
        }

        private void Save(string name, bool known)
        {
            canvas.Window.FinishTyping();
            if (!known) LookPresets.Save(name);
            else canvas.Confirm("Update Look", $"The saved look \"{name}\" is replaced with your current ZFX and sky settings. This can't be undone.", () => LookPresets.Save(name));
        }

        private void DrawLook(string look, Rect area)
        {
            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 1 && canvas.Window.Over(area))
            {
                e.Use();
                OpenLookMenu(look);
            }
            const float more = 28;
            if (canvas.Window.Pressed(new Rect(area.x, area.y, area.width - more, area.height)) && LookPresets.Load(look)) lookName = look;
            canvas.Window.Painter.DrawWash(area, 0.045f + 0.06f * canvas.Window.Lit(area));
            canvas.Window.Fitted(new Rect(area.x + 12, area.y, area.width - more - 14, area.height), look, 0.9f);
            if (canvas.Window.QuietButton(new Rect(area.xMax - more, area.y, more, area.height), "...")) OpenLookMenu(look);
        }

        private void OpenLookMenu(string look)
        {
            string wanted = lookName.Trim();
            var entries = new List<MenuEntry>
            {
                new MenuEntry("Use", () => LookPresets.Load(look)),
                new MenuEntry("Update", () => Save(look, true))
            };
            if (wanted != look && LookPresets.IsAllowed(wanted)) entries.Add(new MenuEntry($"Rename To {wanted}", () => LookPresets.Rename(look, wanted)));
            entries.Add(MenuEntry.Separator());
            entries.Add(new MenuEntry("Delete...", () => canvas.Confirm("Delete Look", $"The look \"{look}\" is deleted for good. This can't be undone.", () => LookPresets.Delete(look))));
            canvas.Window.OpenMenu(entries);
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
            if (canvas.PhotoTile(area, ForestPhotos.Of(preset).Whole, preset.Name, FirstLine(preset.Description), chosen, LookMark)) PresetPicker.Use(preset);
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
                if (canvas.PhotoTile(area, ForestPhotos.OfLive(SkyMoment.Day).Whole, "Day & Night", string.Empty, settings.Mode.Value == SkyMode.DayAndNight, SkyMark)) settings.Mode.Value = SkyMode.DayAndNight;
                return;
            }
            if (index == 1)
            {
                if (canvas.PhotoTile(area, ForestPhotos.Of(SkyMoment.Day).Whole, "The Game's Sky", string.Empty, settings.Mode.Value == SkyMode.Game, SkyMark)) settings.Mode.Value = SkyMode.Game;
                return;
            }
            SkyEntry entry = SkyLibrary.All[index - 2];
            if (canvas.PhotoTile(area, ForestPhotos.Of(entry)?.Whole ?? Unpictured, entry.Name, string.Empty, SkyPanel.IsChosen(entry), SkyMark)) SkyController.Choose(entry);
            if (canvas.Window.Over(area)) canvas.Window.Tip = entry.Description;
        }

        private void DrawMoment(int index, Rect area)
        {
            SkyMoment moment = Moments[index];
            if (canvas.PhotoTile(area, ForestPhotos.Of(moment).Whole, moment.ToString(), string.Empty, WorldPanels.IsNow(moment), TimeMark)) TimeManager.Show(moment);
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
            canvas.Title(view == AppView.Sky ? SkyPanel.Summary() : CasterConfig.Zfx.Enabled.Value ? ZfxShadersPanel.Summary() : "ZFX Is Off");
            canvas.Note("Your game, live behind this window.");
            canvas.Form(view == AppView.Sky ? sky : light, rows: false);
        }
    }
}
