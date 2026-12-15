// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel
    {
        public void BesidePreview(Texture? image, ref Vector2 orbit, Action? footer, Action<IPanelSurface> controls)
        {
            float width = ContentWidth * 0.54f;
            const float gap = 8f;
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(width));
            try
            {
                Rect preview = GUILayoutUtility.GetRect(width, width, GUILayout.ExpandWidth(false));
                lastControl = preview;
                if (image != null) DragPreview(preview, ref orbit);
                if (Event.current.type == EventType.Repaint)
                {
                    skin.DrawControl(preview, true, 0f);
                    if (image != null) GUI.DrawTexture(Shrunk(preview, PreviewMargin), image, ScaleMode.ScaleToFit);
                    else GUI.Label(preview, "Preview unavailable", buttonStyle);
                }
                Hint("Drag to look around your player. Double-click to face forward.");
                if (footer != null) this.HorizontalArea(footer);
            }
            finally { GUILayout.EndVertical(); }
            GUILayout.Space(gap);
            GUILayout.BeginVertical();
            indent += width + gap;
            try { controls(this); }
            finally
            {
                indent -= width + gap;
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }
        }

        private static void DragPreview(Rect area, ref Vector2 orbit)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive, area);
            Event current = Event.current;
            switch (current.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (!GUI.enabled || current.button != 0 || !area.Contains(current.mousePosition)) return;
                    GUIUtility.hotControl = id;
                    if (current.clickCount == 2) orbit = Vector2.zero;
                    current.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != id) return;
                    orbit = PreviewOrbit.Drag(orbit, current.delta.x / area.width, -current.delta.y / area.height);
                    current.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != id) return;
                    GUIUtility.hotControl = 0;
                    current.Use();
                    break;
            }
        }

        public Rect ItemGrid(int rows, out float pitch)
        {
            pitch = compact || Screen.height / host.Scale < 930f ? 76f : 90f;
            return NextRect(rows * pitch);
        }

        public Rect VisibleItems => scrollViewport;

        public bool ItemTile(Rect area, string name, bool equipped, bool sided, bool enabled, Thumbnail thumbnail)
        {
            lastControl = area;
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            try
            {
                Rect tile = Shrunk(area);
                Event current = Event.current;
                if (sided && GUI.enabled && current.type == EventType.MouseDown && current.button == 1 &&
                    tile.Contains(current.mousePosition) && InViewport(current.mousePosition))
                {
                    current.Use();
                    return true;
                }
                DrawButtonSurface(IsPressed(tile) ? Shrunk(tile) : tile, HighlightOf(tile));
                if (current.type == EventType.Repaint)
                {
                    if (equipped) skin.DrawFocusRing(tile);
                    Rect caption = tile;
                    if (Expanded && layerEnabled && thumbnail(out Texture texture, out Rect uv, out float aspect))
                    {
                        float height = Mathf.Min((tile.width - 8f) / aspect, tile.height - ButtonHeight - 6f);
                        Vector2 size = new Vector2(height * aspect, height);
                        Vector2 center = tile.center - Vector2.up * (ButtonHeight * 0.5f);
                        GUI.DrawTextureWithTexCoords(new Rect(center - size * 0.5f, size), texture, uv);
                        caption.yMin = tile.yMax - ButtonHeight;
                    }
                    buttonStyle!.fontSize = FittingFontSize(name, tile.width - 6f, buttonStyle);
                    GUI.Label(caption, name, buttonStyle);
                    if (equipped) skin.DrawTickbox(new Rect(tile.xMax - PanelSkin.TickboxSize - TickboxMargin, tile.y + TickboxMargin, PanelSkin.TickboxSize, PanelSkin.TickboxSize));
                }
                return GUI.Button(tile, GUIContent.none, GUIStyle.none);
            }
            finally { GUI.enabled = previous; }
        }

        public Rect TileMenu(Rect area, string title)
        {
            if (Event.current.type == EventType.Repaint)
            {
                Rect tile = Shrunk(area);
                skin.DrawControl(tile, true, 0f);
                skin.DrawFocusRing(tile);
                buttonStyle!.fontSize = FittingFontSize(title, tile.width - 6f, buttonStyle);
                GUI.Label(new Rect(tile.x, tile.y, tile.width, ButtonHeight), title, buttonStyle);
            }
            return new Rect(area.x + 4f, area.y + ButtonHeight + 1f, area.width - 8f, (area.height - ButtonHeight - 7f) * 0.5f);
        }

        public bool TileOption(Rect area, string text)
        {
            lastControl = area;
            DrawButtonSurface(area, HighlightOf(area));
            if (Event.current.type == EventType.Repaint)
            {
                buttonStyle!.fontSize = FittingFontSize(text, area.width - 6f, buttonStyle);
                GUI.Label(area, text, buttonStyle);
            }
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
        }
    }
}
