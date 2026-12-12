// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Icons;

namespace Zetori.UI
{
    internal sealed class PromptPanel : IDisposable
    {
        private const float Width = 320f;
        private const float BottomMargin = 24f;
        private const float CollapsedTop = 8f;
        private const float PositionSmoothTime = 0.1f;
        private const float MoveThreshold = 4f;

        private readonly Panel panel;
        private readonly bool docksBottom;
        private Vector2 velocity;
        private Vector2 dragStart;
        private bool dragging;
        private bool placed;
        private bool moved;

        internal bool Expanded => panel.Expanded;

        internal bool Contains(Vector2 point) => panel.Rect.Contains(point);

        internal PromptPanel(string title, bool docksBottom = false)
        {
            panel = new Panel(Width, title, IconGlyph.Zetori, ColorSpace.Current.Color) { Expanded = true, IsPrompt = true };
            this.docksBottom = docksBottom;
        }

        internal void Tick(float dt)
        {
            panel.SetAccent(ColorSpace.Current.Color);
            panel.Animate(dt);
            if (TrackDrag()) return;
            if (moved)
            {
                panel.ClampToScreen();
                return;
            }
            Vector2 home = Home();
            if (!placed)
            {
                placed = true;
                panel.SetPosition(home);
                return;
            }
            panel.SetPosition(Vector2.SmoothDamp(panel.Rect.position, home, ref velocity, PositionSmoothTime, Mathf.Infinity, dt));
        }

        private bool TrackDrag()
        {
            if (panel.IsDragging)
            {
                if (!dragging) dragStart = panel.Rect.position;
                dragging = true;
                velocity = Vector2.zero;
                return true;
            }
            if (!dragging) return false;
            dragging = false;
            moved |= (panel.Rect.position - dragStart).magnitude >= MoveThreshold;
            return false;
        }

        private Vector2 Home()
        {
            Rect area = panel.Rect;
            float x = (UiScale.Width - area.width) * 0.5f;
            if (!panel.Expanded) return new Vector2(x, CollapsedTop);
            return new Vector2(x, docksBottom ? UiScale.Height - area.height - BottomMargin : (UiScale.Height - area.height) * 0.5f);
        }

        internal void Draw(Action<IPanelSurface> drawContent)
        {
            Matrix4x4 previous = UiScale.Begin();
            try
            {
                panel.Draw(drawContent);
                if (Event.current.type == EventType.Repaint) PanelOrchestrator.Cover(panel.Rect);
                if (panel.IsDragging) panel.ClampToScreen();
                panel.BringToFront();
            }
            finally { GUI.matrix = previous; }
        }

        public void Dispose() => panel.Dispose();
    }
}
