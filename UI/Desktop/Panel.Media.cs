// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Popups;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel
    {
        private const float MinimumMediaWidth = 66f;
        private const float MediaShape = 9f / 16f;
        private const float MediaInset = 3f;
        private static readonly GUILayoutOption[] StretchTile = { GUILayout.ExpandWidth(true) };

        internal void Menu(IReadOnlyList<MenuEntry> entries)
        {
            if (Surface is PanelWindow window) window.OpenMenu(entries);
        }

        internal int MediaColumns => Mathf.Max(1, Mathf.FloorToInt(Surface.AvailableWidth() / MinimumMediaWidth));

        internal void MediaTile(int columns, string caption, string hint, bool selected, Thumbnail thumbnail, Action open, Action mark)
        {
            Rect area = TileBody(Mathf.Floor(Surface.AvailableWidth() / columns * MediaShape));
            Event current = Event.current;
            if (GUI.enabled && current.type == EventType.MouseDown && current.button == 1 && area.Contains(current.mousePosition))
            {
                current.Use();
                mark();
            }
            if (GUI.Button(area, GUIContent.none, GUIStyle.none)) open();
            if (current.type == EventType.Repaint)
            {
                if (Surface is PanelWindow window)
                {
                    window.DrawTileFrame(area, selected);
                    window.Settle();
                }
                CustomHint(area, hint);
                DrawMedia(area, thumbnail);
            }
            Button(caption, open, mark);
            Hint(hint);
        }

        internal void Picture(Thumbnail thumbnail, float aspect)
        {
            float width = Surface.AvailableWidth();
            Rect area = TileSpace(Mathf.Floor(Mathf.Min(width, width / Mathf.Max(aspect, 0.1f))));
            if (Event.current.type == EventType.Repaint) DrawMedia(area, thumbnail);
        }

        internal static Rect TileSpace(float height) => GUILayoutUtility.GetRect(0f, 10000f, height, height, StretchTile);

        private static Rect TileBody(float height)
        {
            Rect area = TileSpace(height);
            area.xMin++;
            area.xMax--;
            area.yMin++;
            return area;
        }

        internal static void CustomHint(Rect area, string text)
        {
            if (GUI.enabled && Event.current.type == EventType.Repaint && area.Contains(Event.current.mousePosition))
                HoverHelp.Report(text);
        }

        private static void DrawMedia(Rect area, Thumbnail thumbnail)
        {
            var inner = new Rect(area.x + MediaInset, area.y + MediaInset, area.width - MediaInset * 2f, area.height - MediaInset * 2f);
            if (inner.width <= 0f || inner.height <= 0f || !thumbnail(out Texture texture, out Rect uv, out float aspect)) return;
            float height = Mathf.Min(inner.width / aspect, inner.height);
            var size = new Vector2(height * aspect, height);
            GUI.DrawTextureWithTexCoords(new Rect(inner.center - size * 0.5f, size), texture, uv);
        }
    }
}
