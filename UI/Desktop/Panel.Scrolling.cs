// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel
    {
        public PanelRow Row()
        {
            GUILayout.BeginHorizontal(GUILayout.ExpandWidth(true));
            return new PanelRow(GUILayout.EndHorizontal);
        }

        public Vector2 ScrollArea(Vector2 scroll, float maximumHeight, int buttonRows, Action draw)
        {
            var outer = ScrollState;
            scroll = BeginScroll(scroll, Mathf.Min(maximumHeight, buttonRows * (ButtonHeight + RowGap)));
            try { draw(); }
            finally { EndScroll(outer); }
            return scroll;
        }

        private (Rect Viewport, float Offset, bool Inside) ScrollState => (scrollViewport, scrollOffset, inScroll);

        private Vector2 BeginScroll(Vector2 scroll, float height)
        {
            scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUIStyle.none, GUILayout.Height(height));
            scrollViewport = new Rect(scroll.x, scroll.y, ContentWidth, height);
            scrollOffset = scroll.y;
            inScroll = true;
            return scroll;
        }

        private void EndScroll((Rect Viewport, float Offset, bool Inside) outer)
        {
            float contentEnd = GUILayoutUtility.GetRect(0f, 0f).yMax;
            GUILayout.EndScrollView();
            if (Event.current.type == EventType.Repaint) PaintScrollIndicators(GUILayoutUtility.GetLastRect(), contentEnd);
            if (outer.Inside) (scrollViewport, scrollOffset, inScroll) = outer;
            else inScroll = false;
        }

        private void PaintScrollIndicators(Rect viewport, float contentEnd)
        {
            float overflow = contentEnd - viewport.height;
            if (overflow <= ScrollSlack) return;
            Color previous = DimWhenDisabled();
            if (scrollOffset > ScrollSlack) skin.DrawScrollFade(viewport, true);
            if (scrollOffset < overflow - ScrollSlack) skin.DrawScrollFade(viewport, false);
            PaintScrollThumb(viewport, contentEnd, overflow);
            GUI.color = previous;
        }

        private void PaintScrollThumb(Rect viewport, float contentEnd, float overflow)
        {
            float travel = viewport.height - ScrollThumbInset * 2f;
            float height = Mathf.Min(travel, Mathf.Max(ScrollThumbMinimum, travel * viewport.height / contentEnd));
            float y = viewport.y + ScrollThumbInset + (travel - height) * Mathf.Clamp01(scrollOffset / overflow);
            var thumb = new Rect(viewport.xMax - ScrollThumbInset - ScrollThumbWidth, y, ScrollThumbWidth, height);
            bool hovering = GUI.enabled && viewport.Contains(Event.current.mousePosition);
            skin.DrawPill(thumb, PanelSkin.WithAlpha(FillColor(0.5f), hovering ? ScrollThumbHoverAlpha : ScrollThumbRestAlpha));
        }
    }
}
