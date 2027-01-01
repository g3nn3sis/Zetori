// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Shared;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class PresetsPage : AppPage
    {
        private const string CardMark = "presets", BuiltInName = "Zetori Default";
        private const float CardWidth = 236, CardHeight = 96, Gap = 12, Padding = 14, NameRoom = 280;
        private const int NameLength = 24;
        private readonly DiskChangeCheck folder = Presets.WatchFolder();
        private readonly PresetCard card;
        private readonly Action<int, Rect> drawCard;
        private AppCanvas canvas = null!;
        private string[] names = Array.Empty<string>(), saved = Array.Empty<string>();
        private string typed = string.Empty;
        private bool stale = true;

        internal PresetsPage(AppContext context) : base(context)
        {
            card = new PresetCard(context, () => stale = true);
            drawCard = DrawCard;
        }

        internal override bool HasSide(AppView view) => card.Shown != null;

        internal override void Actions(AppView view, List<AppAction> actions) =>
            actions.Add(new AppAction("Import", Presets.Importer.Pick, enabled: !Presets.Importer.IsRunning));

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            if (Event.current.type == EventType.Layout) Refresh();
            canvas.Heading("Save How Everything Is Now");
            DrawSave();
            canvas.Note("A preset keeps your camera, overlays, sound and everything else. ZFX and the sky are saved under Your Looks in Graphics.");
            if (Presets.Importer.Status is { } importing) canvas.Note(importing);
            canvas.Heading("Your Presets");
            if (names.Length > 0) canvas.Mark(CardMark, MarkStyle.Ring, canvas.Theme.CornerRadius);
            canvas.Grid(names.Length + 1, Mathf.Max(1, Mathf.FloorToInt((canvas.Width + Gap) / (CardWidth + Gap))), CardHeight, Gap, drawCard);
            if (names.Length == 0) canvas.Note("Nothing saved yet. Make one for casting, one for playing and one for recording, and switch between them with a click or a key.");
        }

        internal override void DrawSide(AppCanvas canvas, AppView view) => card.Draw(canvas);

        private void Refresh()
        {
            if (Presets.Importer.Poll()) stale = true;
            if (!stale && !folder.Changed()) return;
            stale = false;
            names = Presets.Names();
            saved = Array.ConvertAll(names, name => ReplaysPage.When(Presets.SavedAt(name)));
            int at = Array.IndexOf(names, card.Shown);
            if (at < 0 && names.Length > 0) at = 0;
            card.Show(at < 0 ? null : names[at], at < 0 ? string.Empty : saved[at]);
        }

        private void DrawSave()
        {
            Rect line = canvas.Take(canvas.Line + 2);
            line.height = canvas.Line;
            line.width = Mathf.Min(line.width, NameRoom + canvas.ButtonWidth("Save Preset"));
            string name = typed.Trim();
            bool allowed = PresetCatalog.IsPreset(name);
            bool save = canvas.ButtonFromRight(ref line, "Save Preset", true, allowed);
            typed = Presets.Sanitize(canvas.Window.Field(line, typed, NameLength, "Name this preset", out bool entered));
            if (!allowed || !save && !entered) return;
            canvas.Window.FinishTyping();
            if (names.Contains(name, StringComparer.OrdinalIgnoreCase)) card.AskReplace(canvas, name);
            else Save(name);
        }

        private void Save(string name)
        {
            if (!Presets.Save(name)) return;
            typed = string.Empty;
            stale = true;
            card.Show(name, string.Empty);
        }

        private void DrawCard(int index, Rect area)
        {
            if (index == 0) DrawBuiltIn(area);
            else DrawSaved(names[index - 1], saved[index - 1], area);
        }

        private void DrawBuiltIn(Rect area)
        {
            if (DrawTile(area, BuiltInName, "Every setting as Zetori ships it", "Built in", false)) canvas.Window.Confirm(Context.Content.Setup.AskRestoreDefaults());
        }

        private void DrawSaved(string name, string when, Rect area)
        {
            if (DrawTile(area, name, card.Describe(name), when, true)) card.Load(name);
            if (canvas.Window.Pressed(area, ControlRole.Option)) card.Show(name, when);
            if (canvas.Painting && name == card.Shown) canvas.Window.AimMark(CardMark, name.GetHashCode(), area);
        }

        private bool DrawTile(Rect area, string name, string about, string corner, bool selectable)
        {
            var load = new Rect(area.xMax - Padding - canvas.ButtonWidth("Load"), area.yMax - canvas.Line - 12, canvas.ButtonWidth("Load"), canvas.Line);
            if (canvas.Painting) canvas.Window.Painter.DrawTile(area, selectable ? canvas.Window.Lit(area) : 0, 0);
            bool pressed = canvas.Button(load, "Load");
            if (!canvas.Painting) return pressed;
            canvas.Text(new Rect(area.x + Padding, area.y + 12, area.width - Padding * 2, 22), canvas.Window.ShortenedRow(name, area.width - Padding * 2, 2, true), bold: true, growth: 2);
            canvas.Text(new Rect(area.x + Padding, area.y + 34, area.width - Padding * 2, 17), about, opacity: 0.65f, growth: -1);
            canvas.Text(new Rect(area.x + Padding, load.y, load.x - area.x - Padding * 2, load.height), corner, opacity: 0.45f, growth: -2);
            return pressed;
        }
    }
}
