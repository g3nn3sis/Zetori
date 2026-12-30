// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera.Bookmarks;
using Zetori.UI.Desktop.Workspace.Popups;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class SpotList
    {
        private const string ChipMark = "spots";
        private const float RemoveRoom = 30;
        private readonly List<string> names = new List<string>();
        private AppCanvas canvas = null!;
        private string typed = string.Empty;

        internal void DrawChips(AppCanvas canvas)
        {
            this.canvas = canvas;
            DrawField();
            IReadOnlyList<CameraBookmark> spots = SavedPositions.List.Items;
            if (spots.Count == 0) return;
            names.Clear();
            for (int i = spots.Count - 1; i >= 0; i--) names.Add(spots[i].Name);
            canvas.Space(4);
            bool menu = Event.current.type == EventType.MouseDown && Event.current.button == 1;
            int picked = canvas.Chips(ChipMark, names, -1, out int pointed);
            if (menu && pointed >= 0) OpenMenu(spots[spots.Count - 1 - pointed]);
            else if (picked >= 0) SavedPositions.GoTo(spots[spots.Count - 1 - picked]);
        }

        internal void DrawRows(AppCanvas canvas)
        {
            this.canvas = canvas;
            DrawField();
            IReadOnlyList<CameraBookmark> spots = SavedPositions.List.Items;
            for (int i = spots.Count - 1; i >= 0 && i < spots.Count; i--) DrawRow(spots[i]);
        }

        private void DrawField()
        {
            BookmarkList spots = SavedPositions.List;
            Rect line = canvas.Take(canvas.Line);
            bool save = canvas.ButtonFromRight(ref line, "Save View", enabled: spots.CanAdd);
            typed = canvas.Window.Field(line, typed, BookmarkList.MaximumNameLength, "Name", out bool entered);
            if (save || entered && spots.CanAdd)
            {
                SavedPositions.Add(typed);
                typed = string.Empty;
                canvas.Window.FinishTyping();
            }
            if (spots.Items.Count == 0) canvas.Note("Save where the camera is now and it is one click away here.");
        }

        private void DrawRow(CameraBookmark spot)
        {
            bool go = canvas.Item(canvas.Line + 4, spot.Name, out Rect row, apart: RemoveRoom);
            var remove = new Rect(row.xMax - RemoveRoom + AppCanvas.Bleed, row.y, RemoveRoom, row.height);
            canvas.Text(new Rect(row.x, row.y, row.width - RemoveRoom, row.height), spot.Name, opacity: 0.9f);
            if (canvas.Window.QuietButton(remove, "x")) AskRemove(spot);
            else if (go) SavedPositions.GoTo(spot);
        }

        private void OpenMenu(CameraBookmark spot)
        {
            Event.current.Use();
            canvas.Window.OpenMenu(new List<MenuEntry>
            {
                new MenuEntry("Go There", () => SavedPositions.GoTo(spot)),
                MenuEntry.Separator(),
                new MenuEntry("Delete...", () => AskRemove(spot))
            });
        }

        private void AskRemove(CameraBookmark spot) =>
            canvas.Confirm("Delete Camera Position", $"The saved view \"{spot.Name}\" is removed. This can't be undone.", () => SavedPositions.Remove(spot));
    }
}
