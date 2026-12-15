// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;

namespace Zetori.UI
{
    internal sealed class HoverHelp : IDisposable
    {
        private const float Delay = 0.45f;
        private const float Width = 220f;
        private const float CursorGap = 14f;
        private const int FontSize = 11;

        private static string? reported;
        private static bool reportedByPrompt;

        private readonly int windowId = Panel.NextWindowId();
        private readonly GUIContent content = new GUIContent();
        private string? hovered;
        private bool hoveredByPrompt;
        private bool repainted;
        private float hoveredSince;
        private float height;
        private readonly PanelSkin skin = new PanelSkin(DesktopHost.Instance);
        private GUIStyle? style;

        private bool Showing => hovered != null && CasterConfig.HoverHelp.Value && Time.unscaledTime - hoveredSince >= Delay;

        internal bool FromPrompt => hovered != null && hoveredByPrompt;

        internal static void Report(string text, bool fromPrompt = false)
        {
            if (text.Length == 0) return;
            reported = text;
            reportedByPrompt = fromPrompt;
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
            skin.Ensure(UiScale.Factor, CasterConfig.PanelOpacity.Value, ColorSpace.Current.Color);
            EnsureStyle();
            GUI.Window(windowId, Place(Event.current.mousePosition), DrawWindow, GUIContent.none, GUIStyle.none);
            GUI.BringWindowToFront(windowId);
        }

        private void Advance()
        {
            string? next = reported;
            bool nextByPrompt = reportedByPrompt;
            reported = null;
            reportedByPrompt = false;
            hoveredByPrompt = nextByPrompt;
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
            var area = new Rect(0f, 0f, Width, height);
            skin.DrawControl(area, true, 0f);
            GUI.Label(area, content, style);
        }

        private void EnsureStyle()
        {
            if (style != null) return;
            style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = FontSize,
                wordWrap = true,
                clipping = TextClipping.Clip,
                padding = new RectOffset(7, 7, 5, 5),
                margin = new RectOffset(0, 0, 0, 0)
            };
            style.normal.textColor = Color.white;
        }

        public void Dispose() => skin.Dispose();
    }
}
