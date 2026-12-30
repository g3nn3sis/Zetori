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
using Zetori.UI.Panels.Controls;
using Zetori.World;
using Zetori.Zfx.Shaders;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class LooksPage : AppPage
    {
        private const float PhotoRatio = 9f / 16f, Gap = 10, TitleRoom = 30, LeastPicture = 170, TallestPicture = 460, PictureSide = 380;
        private const int NameLength = 24, OwnSkies = 2;
        private const float PictureFoot = 12, PageFoot = 44, HoldWidth = 136, StepGap = 6;
        private const string SavedMark = "saved looks", TimeMark = "times";
        private static readonly SkyMoment[] Moments = { SkyMoment.Morning, SkyMoment.Day, SkyMoment.Evening, SkyMoment.Night };
        private static readonly Thumbnail Unpictured = SkyPanel.NoPicture;
        private readonly LivePicture picture = new LivePicture();
        private readonly PhotoStrip looks, skies;
        private readonly Action<int, Rect> drawMoment;
        private readonly AppForm light, sky, time;
        private readonly EffectsView effects;
        private AppCanvas canvas = null!;
        private string lookName = string.Empty;

        internal LooksPage(AppContext context) : base(context)
        {
            light = context.Make("Light", ZfxShadersPanel.DrawBeside, AppView.Scene, PanelId.Zfx);
            sky = context.Make("Sky", context.Content.Sky.DrawBeside, AppView.Scene, PanelId.Sky);
            effects = new EffectsView(context);
            looks = new PhotoStrip("Look", DrawPreset);
            skies = new PhotoStrip("Sky", DrawSky);
            drawMoment = DrawMoment;
            time = context.Make("Time", context.Content.World.DrawTimeSettings, AppView.Scene, PanelId.Time);
        }

        internal override bool HasSide(AppView view) => view is AppView.Scene or AppView.FineTune;

        internal override float SideWidth(AppView view) => view == AppView.FineTune ? PictureSide : base.SideWidth(view);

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
                case AppView.Scene:
                    DrawPicture();
                    looks.Draw(canvas, ZfxPresets.All.Count, ChosenLook());
                    skies.Draw(canvas, SkyLibrary.All.Count + OwnSkies, ChosenSky());
                    break;
                case AppView.Effects:
                    effects.Draw(canvas);
                    break;
                default:
                    base.Draw(canvas, view);
                    break;
            }
        }

        private void DrawPicture()
        {
            float strips = (PhotoStrip.TitleHeight + PhotoStrip.Height + canvas.Window.ItemGap * 2) * 2 + PageFoot;
            Rect line = canvas.Take(Mathf.Clamp(canvas.ViewHeight - strips, LeastPicture, TallestPicture));
            picture.Draw(canvas, line, canvas.Corner);
            string look = CasterConfig.Zfx.Enabled.Value ? ZfxShadersPanel.Summary() : "ZFX Is Off", sky = SkyPanel.Summary();
            Rect caption = canvas.LowerThird(line, look, sky);
            canvas.DrawLowerThird(caption, look, sky, canvas.Theme.Accent, picture.Caption(0, caption));
            DrawCompare(line);
        }

        private void DrawCompare(Rect line)
        {
            var hold = new Rect(line.xMax - HoldWidth - PictureFoot, line.yMax - canvas.Line - PictureFoot, HoldWidth, canvas.Line);
            bool enabled = GUI.enabled;
            GUI.enabled &= CasterConfig.Zfx.Enabled.Value;
            canvas.Plate(hold);
            if (canvas.Window.HoldButton(hold, "Hold To Compare")) ZfxController.Compare();
            if (canvas.Window.Over(hold)) canvas.Window.Tip = "Shows the game without ZFX while you hold it.";
            GUI.enabled = enabled;
        }

        private static int ChosenLook()
        {
            if (!CasterConfig.Zfx.Enabled.Value) return -1;
            for (int i = 0; i < ZfxPresets.All.Count; i++)
                if (ZfxPresets.All[i].Name == CasterConfig.Zfx.Preset.Value) return i;
            return -1;
        }

        private static int ChosenSky()
        {
            if (CasterConfig.Sky.Mode.Value == SkyMode.DayAndNight) return 0;
            if (CasterConfig.Sky.Mode.Value == SkyMode.Game) return 1;
            for (int i = 0; i < SkyLibrary.All.Count; i++)
                if (SkyPanel.IsChosen(SkyLibrary.All[i])) return i + OwnSkies;
            return -1;
        }

        private void DrawSaved()
        {
            string[] saved = LookPresets.Names;
            canvas.Heading("Your Looks");
            Rect line = canvas.Take(canvas.Line);
            string name = lookName.Trim();
            bool known = saved.Contains(name, StringComparer.OrdinalIgnoreCase), allowed = LookPresets.IsAllowed(name);
            string caption = known ? "Update" : "Save";
            bool save = canvas.ButtonFromRight(ref line, caption, enabled: allowed);
            lookName = Presets.Sanitize(canvas.Window.Field(line, lookName, NameLength, "Name this look", out bool entered));
            if (allowed && (save || entered)) Save(name, known);
            if (saved.Length == 0)
            {
                canvas.Note("Saves your ZFX and sky settings together, so you can bring them back with one click.");
                return;
            }
            canvas.Space(4);
            bool menu = Event.current.type == EventType.MouseDown && Event.current.button == 1;
            int picked = canvas.Chips(SavedMark, saved, -1, out int pointed);
            if (pointed < 0) return;
            canvas.Window.Tip = "Click to use this look. Right-click for more.";
            if (menu)
            {
                Event.current.Use();
                OpenLookMenu(saved[pointed]);
            }
            else if (picked >= 0 && LookPresets.Load(saved[picked])) lookName = saved[picked];
        }

        private void Save(string name, bool known)
        {
            canvas.Window.FinishTyping();
            if (!known) LookPresets.Save(name);
            else canvas.Confirm("Update Look", $"The saved look \"{name}\" is replaced with your current ZFX and sky settings. This can't be undone.", () => LookPresets.Save(name));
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

        private float TileHeight(int columns, float captions) => Mathf.Floor((canvas.Width - Gap * (columns - 1)) / columns * PhotoRatio) + captions;

        private void DrawPreset(int index)
        {
            ZfxPreset preset = ZfxPresets.All[index];
            bool chosen = CasterConfig.Zfx.Enabled.Value && CasterConfig.Zfx.Preset.Value == preset.Name;
            if (looks.Cell(preset.Name, preset.Description, chosen, ForestPhotos.Of(preset).Whole)) PresetPicker.Use(preset);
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
            if (skies.Cell(entry.Name, entry.Description, SkyPanel.IsChosen(entry), ForestPhotos.Of(entry)?.Whole ?? Unpictured)) SkyController.Choose(entry);
        }

        private void DrawMoment(int index, Rect area)
        {
            SkyMoment moment = Moments[index];
            if (canvas.PhotoTile(area, ForestPhotos.Of(moment).Whole, moment.ToString(), string.Empty, WorldPanels.IsNow(moment), TimeMark)) TimeManager.Show(moment);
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

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            if (view == AppView.FineTune)
            {
                canvas.Space(6);
                DrawCompare(canvas.Screen());
                DrawSaved();
                return;
            }
            canvas.Heading("Time Of Day");
            canvas.Mark(TimeMark, MarkStyle.Ring, canvas.TileRing);
            canvas.Grid(Moments.Length, Moments.Length / 2, TileHeight(Moments.Length / 2, TitleRoom), Gap, drawMoment);
            DrawTimeSteps();
            canvas.Form(time, rows: false);
            DrawSaved();
            DrawSettings("Adjust The Look", light, PanelId.Zfx);
            if (canvas.Button(canvas.Take(canvas.Line), "All Look Settings")) Context.Route.Open(AppView.FineTune);
            DrawSettings("Adjust The Sky", sky, PanelId.Sky);
        }

        private void DrawSettings(string title, AppForm form, PanelId panel)
        {
            ResetButton reset = Context.Reset(panel)!;
            if (canvas.Heading(title, reset.Changed ? "Reset" : null)) Context.Ask(reset.Question);
            canvas.Form(form, rows: false);
        }
    }
}
