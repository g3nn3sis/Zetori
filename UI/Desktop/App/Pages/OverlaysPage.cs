// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;
using Zetori.Hud;
using Zetori.Hud.Editing;
using Zetori.Hud.Looks;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Icons;
using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class OverlaysPage : AppPage
    {
        private const string TileMark = "overlays", SetupMark = "setups";
        private static readonly string[] Setups = HudLooks.All.Select(look => look.Name).ToArray();
        private const float SettingsRoom = 210, LeastStage = 180, TileHeight = 64, NarrowestTile = 104, Gap = 8;
        private readonly HudBoxes boxes = new HudBoxes();
        private SectionId chosen = SectionId.Scoreboard;
        private readonly AppTurn sideTurn = new AppTurn();
        private readonly Action<int> drawSettings;
        private readonly Action<int, Rect> drawTile;
        private AppCanvas canvas = null!;

        internal OverlaysPage(AppContext context) : base(context)
        {
            drawSettings = DrawSettings;
            drawTile = DrawTile;
            sideTurn.Start(Array.IndexOf(AppOverlays.All, chosen));
        }

        internal override void Seek(AppForm form)
        {
            if (form.Source is { } id && Array.IndexOf(AppOverlays.All, id) >= 0) chosen = id;
        }

        internal override bool HasSide(AppView view) => true;

        internal override bool ShowsScreen(AppView view) => true;

        internal override void Actions(AppView view, List<AppAction> actions)
        {
            AddReset(actions, chosen);
            actions.Add(new AppAction("Arrange Full Screen", HudEditor.Begin));
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            float shape = Screen.width / (float)Mathf.Max(1, Screen.height);
            float height = Mathf.Floor(Mathf.Min(canvas.Width / shape, Mathf.Max(LeastStage, canvas.ViewHeight - SettingsRoom)));
            Rect line = canvas.Take(height + 8);
            float width = height * shape;
            var stage = new Rect(line.x + (line.width - width) / 2, line.y + 2, width, height);
            canvas.Window.Photo(stage, canvas.Window.ScreenPicture, 8);
            Arrange(stage);
            canvas.Note("Your screen, live. Drag an overlay to move it, scroll over it to resize it, right-click it to put it back.");
            canvas.Heading("One-Click Setups");
            int setup = canvas.Chips(SetupMark, Setups, -1, out int pointed);
            if (setup >= 0) HudLookApplier.Apply(HudLooks.All[setup]);
            if (pointed >= 0) canvas.Window.Tip = HudLooks.All[pointed].Description;
            canvas.Heading("Overlays");
            canvas.Mark(TileMark, MarkStyle.Ring, canvas.Theme.CornerRadius);
            int count = AppOverlays.All.Length, fits = Mathf.FloorToInt((canvas.Width + Gap) / (NarrowestTile + Gap));
            canvas.Grid(count, fits >= count ? count : count / 2, TileHeight, Gap, drawTile);
        }

        private void Arrange(Rect stage)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            Event e = Event.current;
            if (e.type == EventType.Layout) boxes.Measure();
            float scale = Screen.width / Mathf.Max(1, stage.width);
            Vector2 pixel = (e.mousePosition - stage.position) * scale;
            bool over = canvas.Window.Over(stage);
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown when over && GUI.enabled && boxes.Hit(pixel) is { } pressed:
                    if (Find(pressed) is { } id) chosen = id;
                    if (e.button == 1) pressed.Reset();
                    else
                    {
                        boxes.BeginDrag(pressed, pixel);
                        GUIUtility.hotControl = control;
                    }
                    e.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == control:
                    boxes.Drag(pixel);
                    e.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == control:
                    boxes.EndDrag();
                    GUIUtility.hotControl = 0;
                    e.Use();
                    break;
                case EventType.ScrollWheel when over && boxes.Hit(pixel) is { } scrolled:
                    HudBoxes.Resize(scrolled, e.delta.y);
                    e.Use();
                    break;
                case EventType.Repaint:
                    PaintBoxes(stage, scale, over ? boxes.Hit(pixel) : null);
                    break;
            }
        }

        private void PaintBoxes(Rect stage, float scale, HudPlacement? pointed)
        {
            foreach ((HudPlacement placement, Rect area) in boxes.All)
            {
                var box = Rect.MinMaxRect(
                    Mathf.Max(stage.x + 2, stage.x + area.xMin / scale - 3), Mathf.Max(stage.y + 2, stage.y + area.yMin / scale - 3),
                    Mathf.Min(stage.xMax - 2, stage.x + area.xMax / scale + 3), Mathf.Min(stage.yMax - 2, stage.y + area.yMax / scale + 3));
                if (box.width < 4 || box.height < 4) continue;
                bool picked = Find(placement) == chosen;
                bool lit = placement == pointed || placement == boxes.Dragging;
                canvas.Window.Ring(box, picked ? canvas.Theme.Accent : new Color(1, 1, 1, lit ? 0.9f : 0.4f), picked || lit ? 2 : 1, 4);
            }
        }

        private static SectionId? Find(HudPlacement placement)
        {
            foreach (SectionId id in AppOverlays.All)
                if (SectionCatalog.Title(id) == placement.Name) return id;
            return null;
        }

        private void DrawTile(int index, Rect area)
        {
            SectionId id = AppOverlays.All[index];
            ConfigEntry<bool> entry = AppOverlays.Switch(id);
            if (canvas.Painting) canvas.Window.Painter.DrawTile(area, canvas.Window.Lit(area));
            entry.Value = canvas.Window.Switch(new Rect(area.xMax - 44, area.y + 6, 38, 24), entry.Value);
            if (canvas.Window.Pressed(area)) chosen = id;
            if (!canvas.Painting) return;
            if (chosen == id) canvas.Window.AimMark(TileMark, (int)id, area);
            canvas.Icon(new Rect(area.x + 12, area.y + 11, 14, 14), IconLibrary.Graphic(SectionCatalog.Icon(id)), WindowSkin.WithAlpha(canvas.Theme.Text, 0.8f));
            canvas.Window.Fitted(new Rect(area.x + 12, area.yMax - 27, area.width - 16, 18), SectionCatalog.Title(id), 0.95f);
        }

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            canvas.Switch(sideTurn, Array.IndexOf(AppOverlays.All, chosen), drawSettings);
        }

        private void DrawSettings(int index)
        {
            SectionId id = AppOverlays.All[index];
            canvas.Space(4);
            canvas.Title(SectionCatalog.Title(id));
            canvas.Note(SectionCatalog.Description(id));
            canvas.Space(4);
            canvas.Form(Context.Form(id), rows: false);
        }
    }
}
