// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Edges;

namespace Zetori.UI.Desktop.App
{
    internal sealed partial class AppShell
    {
        private const float EdgeReach = 5, CornerReach = 14;
        private AppFrame frame, deckPlace;
        private AppFrame grabbedFrame;
        private Vector2 grabbedAt;
        private WindowEdge resizing;
        private int moveControl;
        private readonly AppGlide glide = new AppGlide();
        private float unitsSeen;
        private bool saved = true, holding;

        internal float Top { get; set; } = Margin;

        internal float Bottom { get; set; } = float.PositiveInfinity;

        private AppFrame Room { get; set; }

        internal bool Unfolded => unfolded && !Folded;

        private bool Folded => settings.Folded.Value;

        private AppFrame DeckFrame
        {
            get
            {
                AppFrame foot = AppFrame.AtFoot(Room, DeckLayout.FoldedWidth, DeckLayout.Height);
                return deckPlace.Width <= 0 ? foot : new AppFrame(deckPlace.X, deckPlace.Y, foot.Width, foot.Height).Held(Room);
            }
        }

        private float OpenHeight => settings.Maximized.Value ? Room.Height : frame.Within(Room).Height;

        internal void Unfold() => settings.Folded.Value = false;

        internal void Restore()
        {
            frame = AppFrame.TryParse(settings.Frame.Value, out AppFrame stored) ? stored : default;
            deckPlace = AppFrame.TryParse(settings.Deck.Value, out AppFrame place) ? place : default;
        }

        internal void Reset()
        {
            settings.Frame.Value = string.Empty;
            settings.Deck.Value = string.Empty;
            settings.Maximized.Value = settings.Folded.Value = false;
            frame = deckPlace = default;
        }

        public Rect Place(float screenWidth, float screenHeight)
        {
            float bottom = Mathf.Min(Bottom, screenHeight - Margin);
            Room = new AppFrame(Margin, Top, screenWidth - Margin * 2, Mathf.Max(AppFrame.LeastHeight, bottom - Top));
            Rescale(screenHeight);
            if (frame.Width <= 0) frame = AppFrame.Centred(Room);
            AppFrame wanted = Folded ? DeckFrame : settings.Maximized.Value ? Room : frame.Within(Room);
            AppFrame shown = glide.Step(wanted, Mathf.Min(Time.unscaledDeltaTime, LongestStep), Still || holding);
            return new Rect(shown.X, shown.Y, shown.Width, shown.Height);
        }

        private void Rescale(float screenHeight)
        {
            float units = Screen.height / Mathf.Max(1, screenHeight), before = unitsSeen;
            unitsSeen = units;
            if (before <= 0 || Mathf.Approximately(before, units) || frame.Width <= 0) return;
            frame = frame.Rescaled(before / units).Within(Room);
            if (deckPlace.Width > 0) deckPlace = deckPlace.Rescaled(before / units);
            glide.Forget();
            Begin();
            saved = false;
        }

        private static Vector2 ScreenPoint => WindowSurface.ScreenArea(new Rect(Event.current.mousePosition, Vector2.zero)).position;

        private void Resize(WindowSurface window, Vector2 size)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            Event e = Event.current;
            EventType type = e.GetTypeForControl(control);
            if (GUIUtility.hotControl == control)
            {
                if (type == EventType.MouseDrag)
                {
                    Vector2 by = ScreenPoint - grabbedAt;
                    frame = grabbedFrame.Resized(resizing, by.x, by.y, Room);
                    saved = false;
                    e.Use();
                }
                else if (type == EventType.MouseUp || e.rawType == EventType.MouseUp || !GUI.enabled) Release(e);
                return;
            }
            if (settings.Maximized.Value || Folded || !GUI.enabled) return;
            Vector2 point = e.mousePosition;
            WindowEdge edge = EdgeZones.Hit((point.x, point.y), (size.x, size.y), EdgeReach, CornerReach);
            if (edge == WindowEdge.None) return;
            if (type == EventType.Repaint) PaintEdge(window, size, edge);
            if (type != EventType.MouseDown || e.button != 0) return;
            resizing = edge;
            Grab(control, e);
        }

        private static void PaintEdge(WindowSurface window, Vector2 size, WindowEdge edge)
        {
            const float length = 44, thickness = 3;
            Color color = window.CurrentTheme.Accent;
            if ((edge & (WindowEdge.Left | WindowEdge.Right)) != 0)
                window.Painter.DrawBead(new Rect((edge & WindowEdge.Left) != 0 ? 1 : size.x - thickness - 1, (size.y - length) / 2, thickness, length), color);
            if ((edge & (WindowEdge.Top | WindowEdge.Bottom)) != 0)
                window.Painter.DrawBead(new Rect((size.x - length) / 2, (edge & WindowEdge.Top) != 0 ? 1 : size.y - thickness - 1, length, thickness), color);
        }

        private void Move(WindowSurface window, Vector2 size, Rect handle)
        {
            moveControl = GUIUtility.GetControlID(FocusType.Passive);
            Event e = Event.current;
            EventType type = e.GetTypeForControl(moveControl);
            if (GUIUtility.hotControl == moveControl)
            {
                if (type == EventType.MouseDrag)
                {
                    if (settings.Maximized.Value && !Folded) Detach(size);
                    Vector2 by = ScreenPoint - grabbedAt;
                    if (Folded) deckPlace = grabbedFrame.Moved(by.x, by.y).Held(Room);
                    else frame = grabbedFrame.Moved(by.x, by.y).Within(Room);
                    saved = false;
                    e.Use();
                }
                else if (type == EventType.MouseUp || e.rawType == EventType.MouseUp || !GUI.enabled) Release(e);
                return;
            }
            if (!GUI.enabled || type != EventType.MouseDown || e.button != 0 || !window.Over(handle)) return;
            if (e.clickCount == 2)
            {
                if (Folded) Unfold();
                else settings.Maximized.Value = !settings.Maximized.Value;
                e.Use();
                return;
            }
            Grab(moveControl, e);
        }

        private void Detach(Vector2 size)
        {
            settings.Maximized.Value = false;
            float width = Mathf.Min(frame.Width, Room.Width);
            float share = Mathf.Clamp01((grabbedAt.x - Room.X) / Mathf.Max(1, size.x));
            grabbedFrame = new AppFrame(grabbedAt.x - width * share, Room.Y, width, frame.Height);
        }

        private void Grab(int control, Event e)
        {
            GUIUtility.hotControl = control;
            holding = true;
            grabbedAt = ScreenPoint;
            grabbedFrame = Folded ? DeckFrame : frame.Within(Room);
            e.Use();
        }

        private void Release(Event e)
        {
            holding = false;
            GUIUtility.hotControl = 0;
            if (e.type == EventType.MouseUp) e.Use();
        }

        private void Save()
        {
            if (GUIUtility.hotControl == 0) holding = false;
            if (saved || holding || Event.current.type != EventType.Repaint) return;
            saved = true;
            settings.Frame.Value = frame.Format();
            settings.Deck.Value = deckPlace.Width > 0 ? deckPlace.Format() : string.Empty;
        }
    }
}
