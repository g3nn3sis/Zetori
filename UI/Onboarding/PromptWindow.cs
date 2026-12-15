// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.UI.Onboarding
{
    internal class PromptWindow : IHintPrompt
    {
        public const float Width = 320f;
        private const float BottomMargin = 24f;
        private const float CollapsedTop = 8f;
        private const float PositionSmoothTime = 0.1f;
        private const float MoveThreshold = 4f;

        private readonly PanelHost host;
        private readonly Panel panel;
        private readonly Func<Color32>? accent;
        private readonly Action<Rect>? cover;
        private readonly bool docksBottom;
        private Vector2 velocity;
        private Vector2 dragStart;
        private bool dragging;
        private bool placed;
        private bool moved;

        public bool Expanded => panel.Expanded;

        public bool Hovered
        {
            get
            {
                if (Mouse.current is not Mouse mouse) return false;
                Vector2 pixels = mouse.position.ReadValue();
                return Contains(new Vector2(pixels.x, Screen.height - pixels.y) / host.Scale);
            }
        }

        public bool Contains(Vector2 point) => panel.Rect.Contains(point);

        public PromptWindow(PanelHost host, string title, bool docksBottom = false)
            : this(host, new Panel(Width, title, host, host.Theme?.Accent ?? Color.white), docksBottom)
        {
        }

        public PromptWindow(PanelHost host, Panel panel, bool docksBottom = false, Func<Color32>? accent = null, Action<Rect>? cover = null)
        {
            this.host = host;
            this.panel = panel;
            this.accent = accent;
            this.cover = cover;
            panel.Expanded = true;
            panel.IsPrompt = true;
            this.docksBottom = docksBottom;
        }

        public void Tick(float dt)
        {
            if (accent != null) panel.SetAccent(accent());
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
            float x = (Screen.width / host.Scale - area.width) * 0.5f;
            if (!panel.Expanded) return new Vector2(x, CollapsedTop);
            return new Vector2(x, docksBottom ? Screen.height / host.Scale - area.height - BottomMargin : (Screen.height / host.Scale - area.height) * 0.5f);
        }

        public void Draw(Action<IPanelSurface> drawContent)
        {
            Matrix4x4 previous = GUI.matrix;
            float scale = host.Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            try
            {
                panel.Draw(drawContent);
                if (Event.current.type == EventType.Repaint) cover?.Invoke(panel.Rect);
                if (panel.IsDragging) panel.ClampToScreen();
                panel.BringToFront();
            }
            finally { GUI.matrix = previous; }
        }

        public void Dispose() => panel.Dispose();
    }
}
