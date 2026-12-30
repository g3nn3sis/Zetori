// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera;
using Zetori.Replay;
using Zetori.UI.Icons;
using Zetori.UI.Panels;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class StageView
    {
        private const float SettingsRoom = 196, LeastHeight = 180;
        private const float Tool = 34, ToolGap = 6, ToolInset = 12, Lamp = 8;
        private const int CaptionPart = 0, RoomPart = 1, ToolPart = 2;
        private readonly AppContext context;
        private readonly LivePicture picture = new LivePicture();
        private readonly SpotList spots;
        private readonly AppForm angle;
        private readonly Action left, right;
        private AppCanvas canvas = null!;

        internal StageView(AppContext context, SpotList spots)
        {
            this.context = context;
            this.spots = spots;
            angle = context.Make("Angle", ViewPanels.DrawAngle);
            left = DrawAngle;
            right = DrawSpots;
        }

        internal void Draw(AppCanvas canvas)
        {
            this.canvas = canvas;
            float shape = Screen.width / (float)Mathf.Max(1, Screen.height);
            float height = Mathf.Floor(Mathf.Min(canvas.Width / shape, Mathf.Max(LeastHeight, canvas.ViewHeight - SettingsRoom))), width = Mathf.Min(canvas.Width, height * shape);
            Rect line = canvas.Take(height + 4);
            var stage = new Rect(line.x + (line.width - width) / 2, line.y + 2, width, height);
            picture.Draw(canvas, stage, canvas.Corner);
            DrawCaption(stage);
            DrawRoom(stage);
            DrawTools(stage);
            canvas.Split(0.5f, left, right);
        }

        private void DrawCaption(Rect stage)
        {
            AppPlayer? player = context.Roster.Filmed;
            string name = player?.Name ?? "Nobody", about = AppShell.Describe(CameraManager.ActiveMode);
            Rect area = canvas.LowerThird(stage, name, about);
            canvas.DrawLowerThird(area, name, about, player?.Color ?? Color.gray, picture.Caption(CaptionPart, area));
        }

        private void DrawRoom(Rect stage)
        {
            string text = ReplaySession.IsReplaying ? "Replay" : context.Room.Joined ? context.Room.Code : string.Empty;
            bool recording = ReplaySession.IsRecording;
            float lamp = recording ? Lamp + 8 : 0;
            var area = new Rect(stage.x + ToolInset, stage.y + ToolInset, canvas.Window.Measure(text) + 22 + lamp, 28);
            float level = picture.Caption(RoomPart, area);
            if (level <= 0 || text.Length == 0 || !canvas.Painting) return;
            Color outer = GUI.color;
            GUI.color = outer * new Color(1, 1, 1, level);
            canvas.Plate(area);
            if (recording) canvas.Window.Dot(new Rect(area.x + 10, area.center.y - Lamp / 2, Lamp, Lamp), AppShell.RecordInk);
            canvas.Text(new Rect(area.x + 11 + lamp, area.y, area.width, area.height), text, ink: Color.white);
            GUI.color = outer;
        }

        private void DrawTools(Rect stage)
        {
            int count = AppOverlays.All.Length;
            float side = Mathf.Min(Tool, (stage.height - ToolInset * 2) / count - ToolGap), tall = (side + ToolGap) * count;
            var block = new Rect(stage.xMax - ToolInset - side, stage.y + ToolInset, side, tall);
            float level = picture.Control(ToolPart, block);
            Color outer = GUI.color;
            GUI.color = outer * new Color(1, 1, 1, level);
            for (int i = 0; i < count; i++) DrawTool(AppOverlays.All[i], new Rect(block.x, block.y + i * (side + ToolGap), side, side));
            GUI.color = outer;
        }

        private void DrawTool(PanelId id, Rect area)
        {
            var entry = AppOverlays.Switch(id);
            if (canvas.Window.Pressed(area, Workspace.Navigation.ControlRole.Option)) entry.Value = !entry.Value;
            float amount = canvas.Window.Eased(entry.Value);
            if (!canvas.Painting) return;
            canvas.Plate(area);
            canvas.Window.Painter.DrawChosen(area, amount);
            canvas.Window.Painter.DrawWash(area, 0.12f * canvas.Window.Lit(area));
            Color ink = Color.Lerp(new Color(1, 1, 1, 0.72f), canvas.Window.Painter.Contrast(canvas.Theme.Accent), amount);
            canvas.Icon(new Rect(area.center.x - 7, area.center.y - 7, 14, 14), IconLibrary.Graphic(PanelCatalog.Icon(id)), ink);
            if (canvas.Window.Over(area)) canvas.Window.Tip = entry.Value ? $"Hide {PanelCatalog.Title(id)}" : $"Show {PanelCatalog.Title(id)}";
        }

        private void DrawAngle()
        {
            if (canvas.Heading("Angle", "All Camera Settings")) context.Route.Open(AppView.Camera);
            canvas.Form(angle, rows: false);
        }

        private void DrawSpots()
        {
            canvas.Heading("Saved Spots");
            spots.DrawChips(canvas);
        }
    }
}
