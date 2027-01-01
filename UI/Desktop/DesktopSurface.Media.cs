// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop
{
    internal sealed partial class DesktopSurface
    {
        private const float MediaInset = 3f;
        private static readonly GUILayoutOption[] StretchTile = { GUILayout.ExpandWidth(true) };

        internal void Picture(Thumbnail thumbnail, float aspect)
        {
            float width = Surface.AvailableWidth();
            Rect area = TileSpace(Mathf.Floor(Mathf.Min(width, width / Mathf.Max(aspect, 0.1f))));
            if (Event.current.type == EventType.Repaint) DrawMedia(area, thumbnail);
        }

        private static Rect TileSpace(float height) => GUILayoutUtility.GetRect(0f, 10000f, height, height, StretchTile);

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
