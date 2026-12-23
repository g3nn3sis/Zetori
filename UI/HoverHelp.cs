// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.UI.Desktop.Styling;

namespace Zetori.UI
{
    internal sealed class HoverHelp : IDisposable
    {
        private const float Delay = 0.45f;
        private const float Width = 220f;
        private const float CursorGap = 14f;
        private const int FontSize = 11;

        private static string? reported;

        private readonly int windowId = WindowIds.Next();
        private readonly GUIContent content = new GUIContent();
        private string? hovered;
        private bool repainted;
        private float hoveredSince;
        private float height;
        private readonly GUI.WindowFunction drawWindow;
        private Theme? styledTheme;
        private int styledRevision = -1;
        private GUIStyle? style;

        internal HoverHelp() => drawWindow = DrawWindow;

        private bool Showing => hovered != null && CasterConfig.HoverHelp.Value && Time.unscaledTime - hoveredSince >= Delay;

        internal static void Report(string text)
        {
            if (text.Length == 0) return;
            reported = text;
        }

        internal void Draw()
        {
            EventType type = Event.current.type;
            if (type == EventType.Repaint) repainted = true;
            else if (type == EventType.Layout && repainted)
            {
                repainted = false;
                Advance();
            }
            if (!Showing) return;
            Theme theme = DesktopHost.Instance.Theme;
            EnsureStyle(theme);
            GUI.Window(windowId, Place(Event.current.mousePosition), drawWindow, GUIContent.none, theme.Skin.box);
            GUI.BringWindowToFront(windowId);
        }

        private void Advance()
        {
            string? next = reported;
            reported = null;
            if (next == hovered) return;
            hovered = next;
            hoveredSince = Time.unscaledTime;
            content.text = next ?? string.Empty;
            height = 0f;
        }

        private Rect Place(Vector2 mouse)
        {
            if (height <= 0f) height = Mathf.Ceil(style!.CalcHeight(content, Width));
            float x = mouse.x + CursorGap;
            if (x + Width > UiScale.Width) x = mouse.x - CursorGap - Width;
            float y = mouse.y + CursorGap;
            if (y + height > UiScale.Height) y = mouse.y - CursorGap - height;
            return UiScale.ClampToScreen(new Rect(x, y, Width, height));
        }

        private void DrawWindow(int id)
        {
            GUI.Label(new Rect(0f, 0f, Width, height), content, style);
        }

        private void EnsureStyle(Theme theme)
        {
            if (styledTheme == theme && styledRevision == theme.Revision) return;
            style ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = FontSize,
                wordWrap = true,
                clipping = TextClipping.Clip,
                padding = new RectOffset(7, 7, 5, 5),
                margin = new RectOffset(0, 0, 0, 0)
            };
            DesktopHost.ApplyText(style, theme);
            height = 0f;
            styledTheme = theme;
            styledRevision = theme.Revision;
        }

        public void Dispose()
        {
            reported = null;
            styledTheme = null;
            style = null;
        }
    }
}
