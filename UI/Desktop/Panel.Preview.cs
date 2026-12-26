// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel
    {
        private static readonly GUILayoutOption[] StretchTile = { GUILayout.ExpandWidth(true) };
        private GUILayoutOption[]? previewColumn;
        private float previewWidth;
        private bool pointerInCollection;

        public void BesidePreview(Texture? image, ref Vector2 orbit, Action? footer, Action<IPanelSurface> controls)
        {
            const float gap = 8f;
            float available = Surface.AvailableWidth();
            float width = available * 0.54f;
            if (previewColumn == null || previewWidth != width)
            {
                previewWidth = width;
                previewColumn = new[] { GUILayout.Width(width) };
            }
            using (Row())
            {
                GUILayout.BeginVertical(previewColumn);
                try
                {
                    Rect preview = Reserve(Mathf.Floor(image != null ? width * image.height / image.width : width));
                    DragPreview(preview, image != null, ref orbit);
                    if (Event.current.type == EventType.Repaint)
                    {
                        GUI.skin.box.Draw(preview, GUIContent.none, false, false, false, false);
                        if (image != null) GUI.DrawTexture(Inset(preview), image, ScaleMode.ScaleAndCrop);
                        else GUI.Label(preview, "Preview unavailable");
                        if (image != null) CustomHint(preview, "Drag to look around your player. Double-click to face forward.");
                    }
                    if (footer != null) this.HorizontalArea(footer);
                }
                finally { GUILayout.EndVertical(); }
                GUILayout.Space(gap);
                GUILayout.BeginVertical();
                try { controls(this); }
                finally { GUILayout.EndVertical(); }
            }
        }

        private static void DragPreview(Rect area, bool available, ref Vector2 orbit)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive, area);
            Event current = Event.current;
            if (!available || !GUI.enabled || current.type == EventType.Ignore)
            {
                if (GUIUtility.hotControl == id) GUIUtility.hotControl = 0;
                return;
            }
            switch (current.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (current.button != 0 || !area.Contains(current.mousePosition)) return;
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

        private static float TileButtonHeight => GUI.skin.button.fixedHeight + GUI.skin.button.margin.top;

        internal float TilePitch
        {
            get
            {
                float minimum = host.Theme.Compact || Screen.height / host.Scale < 930f ? 76f : 90f;
                return Mathf.Max(minimum, TileButtonHeight * 3f + 8f);
            }
        }

        internal void TrackCollection(Vector2 scroll, float height)
        {
            var viewport = new Rect(scroll.x, scroll.y, Surface.AvailableWidth(), height);
            pointerInCollection = viewport.Contains(Event.current.mousePosition);
        }

        internal static void CustomHint(Rect area, string text)
        {
            if (GUI.enabled && Event.current.type == EventType.Repaint && area.Contains(Event.current.mousePosition))
                HoverHelp.Report(text);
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

        internal void ItemTile(float pitch, string name, string hint, bool equipped, bool sided, bool enabled, Thumbnail thumbnail, Action select)
        {
            bool previous = GUI.enabled;
            GUI.enabled &= enabled;
            try
            {
                Rect image = TileBody(pitch - TileButtonHeight);
                Event current = Event.current;
                bool hover = GUI.enabled && pointerInCollection && image.Contains(current.mousePosition);
                if (sided && hover && current.type == EventType.MouseDown && current.button == 1)
                {
                    current.Use();
                    select();
                }
                if (GUI.Button(image, GUIContent.none, GUIStyle.none)) select();
                if (current.type == EventType.Repaint)
                {
                    if (Surface is PanelWindow window)
                    {
                        window.DrawTileFrame(image, equipped);
                        window.Settle();
                    }
                    if (pointerInCollection) CustomHint(image, hint);
                    if (previous && image.width > 8f && thumbnail(out Texture texture, out Rect uv, out float aspect))
                    {
                        float height = Mathf.Min((image.width - 8f) / aspect, image.height - 6f);
                        Vector2 size = new Vector2(height * aspect, height);
                        GUI.DrawTextureWithTexCoords(new Rect(image.center - size * 0.5f, size), texture, uv);
                    }
                }
                if (sided) Button(name, select, select);
                else Button(name, select);
                Hint(hint);
            }
            finally { GUI.enabled = previous; }
        }

        internal bool TileMenu(float pitch, string title)
        {
            Rect heading = TileBody(pitch - TileButtonHeight * 2f);
            if (Event.current.type == EventType.Repaint)
            {
                GUI.skin.button.Draw(heading, GUIContent.none, false, false, true, false);
                GUI.Label(heading, title);
            }
            heading.height = pitch;
            return GUI.enabled && pointerInCollection && heading.Contains(Event.current.mousePosition);
        }
    }
}
