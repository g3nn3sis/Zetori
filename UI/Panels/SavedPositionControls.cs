// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera.Bookmarks;

namespace Zetori.UI.Panels
{
    internal sealed class SavedPositionControls
    {
        private string name = string.Empty;

        internal void Draw(IPanelSurface panel)
        {
            if (!panel.Fold("Saved Positions")) return;
            panel.Indented(() => DrawList(panel));
        }

        private void DrawList(IPanelSurface panel)
        {
            BookmarkList positions = SavedPositions.List;
            using (panel.Row())
            {
                name = panel.TextField(name, BookmarkList.MaximumNameLength);
                panel.Hint("Type a name for this view, or leave it empty.");
                panel.Button("Save View", () =>
                {
                    SavedPositions.Add(name);
                    name = string.Empty;
                }, positions.CanAdd);
                panel.Hint("Keep the current camera view under the name typed beside it.");
            }
            for (int i = 0; i < positions.Items.Count; i++)
            {
                CameraBookmark position = positions.Items[i];
                using (panel.Row())
                {
                    panel.Button(position.Name, () => SavedPositions.GoTo(position));
                    panel.Hint("Move the freecam to this view, using your camera transition.");
                    panel.Button("Delete", () => panel.Confirm("Delete Camera Position",
                        $"The saved view \"{position.Name}\" is removed. This can't be undone.", () => SavedPositions.Remove(position)));
                    panel.Hint("Delete this saved view.");
                }
            }
        }
    }
}
