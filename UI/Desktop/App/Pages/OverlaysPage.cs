// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;
using Zetori.Hud;
using Zetori.Hud.Editing;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class OverlaysPage : AppPage
    {
        private const string RowMark = "overlays";
        private const float TallestStage = 350, RowHeight = 36;
        private readonly HudBoxes boxes = new HudBoxes();
        private PanelId chosen = PanelId.Scoreboard;
        private readonly AppTurn sideTurn = new AppTurn();
        private readonly Action<int> drawSettings;
        private AppCanvas canvas = null!;

        internal OverlaysPage(AppContext context) : base(context)
        {
            drawSettings = DrawSettings;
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
            float height = Mathf.Min(TallestStage, Mathf.Floor(canvas.Width / shape));
            Rect line = canvas.Take(height + 8);
            float width = height * shape;
            var stage = new Rect(line.x + (line.width - width) / 2, line.y + 2, width, height);
            canvas.Window.Photo(stage, canvas.Window.ScreenPicture, 8);
            Arrange(stage);
            canvas.Note("Your screen, live. Drag an overlay to move it, scroll over it to resize it, right-click it to put it back.");
            canvas.Space(6);
            canvas.Mark(RowMark);
            foreach (PanelId id in AppOverlays.All) DrawRow(id);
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

        private static PanelId? Find(HudPlacement placement)
        {
            foreach (PanelId id in AppOverlays.All)
                if (PanelCatalog.Title(id) == placement.Name) return id;
            return null;
        }

        private void DrawRow(PanelId id)
        {
            ConfigEntry<bool> entry = AppOverlays.Switch(id);
            Rect row = canvas.Take(RowHeight);
            var control = new Rect(row.xMax - 40, row.y, 42, row.height);
            entry.Value = canvas.Window.Switch(control, entry.Value);
            var area = new Rect(row.x - AppCanvas.Bleed, row.y, row.width - 40, row.height);
            if (canvas.Window.Pressed(area)) chosen = id;
            if (!canvas.Painting) return;
            var plate = new Rect(area.x, area.y, row.width + AppCanvas.Bleed * 2, area.height);
            if (chosen == id) canvas.Window.AimMark(RowMark, (int)id, plate);
            canvas.Window.Painter.DrawWash(plate, 0.07f * canvas.Window.Lit(area));
            canvas.Icon(new Rect(row.x + 2, row.center.y - 7, 14, 14), IconLibrary.Graphic(PanelCatalog.Icon(id)), PanelSkin.WithAlpha(canvas.Theme.Text, 0.75f));
            canvas.Text(new Rect(row.x + 28, row.y, 240, row.height), PanelCatalog.Title(id));
        }

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            canvas.Switch(sideTurn, Array.IndexOf(AppOverlays.All, chosen), drawSettings);
        }

        private void DrawSettings(int index)
        {
            PanelId id = AppOverlays.All[index];
            canvas.Space(4);
            canvas.Title(PanelCatalog.Title(id));
            canvas.Note(PanelCatalog.Description(id));
            canvas.Space(4);
            canvas.Form(Context.Form(id), rows: false);
        }
    }
}
