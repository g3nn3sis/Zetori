// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Docking;
using Zetori.UI.Desktop.Workspace.Headers;

namespace Zetori.UI.Desktop.App
{
    internal sealed partial class AppShell : IWindowShell
    {
        private const float Margin = 10;
        private const float HeaderHeight = 54;
        private const float WindowButton = 28;
        private const float EdgeReach = 5, CornerReach = 14;
        private readonly AppSettings settings;
        private readonly AppRoute route;
        private readonly AppCard[] cards;
        private readonly List<PanelState> states = new List<PanelState>();
        private readonly Func<PanelId, bool> available;
        private readonly Action hide;
        private readonly PanelState own = new PanelState();
        private AppFrame frame;
        private AppFrame grabbedFrame;
        private Vector2 grabbedAt;
        private WindowEdge resizing;
        private int moveControl;
        private bool saved = true;

        internal AppShell(AppSettings settings, AppRoute route, AppCard[] cards, Func<PanelId, bool> available, Action search, Action hide)
        {
            this.settings = settings;
            this.route = route;
            this.cards = cards;
            this.available = available;
            this.search = search;
            this.hide = hide;
            Restore();
        }

        internal float Top { get; set; } = Margin;

        internal float Bottom { get; set; } = float.PositiveInfinity;

        public IReadOnlyList<PanelState> States => states;

        private AppFrame Room { get; set; }

        internal void Restore() => frame = AppFrame.TryParse(settings.Frame.Value, out AppFrame stored) ? stored : default;

        internal void Reset()
        {
            settings.Frame.Value = string.Empty;
            settings.Maximized.Value = false;
            frame = default;
        }

        public Rect Place(float screenWidth, float screenHeight)
        {
            float bottom = Mathf.Min(Bottom, screenHeight - Margin);
            Room = new AppFrame(Margin, Top, screenWidth - Margin * 2, Mathf.Max(AppFrame.LeastHeight, bottom - Top));
            if (frame.Width <= 0) frame = AppFrame.Centred(Room);
            AppFrame shown = settings.Maximized.Value ? Room : frame.Within(Room);
            return new Rect(shown.X, shown.Y, shown.Width, shown.Height);
        }

        public void Draw(PanelWindow window, Vector2 size)
        {
            Theme theme = window.CurrentTheme;
            Resize(window, size);
            float side = SidebarSpan;
            DrawSidebar(window, theme, new Rect(Margin, Margin, side, size.y - Margin * 2));
            float left = Margin * 2 + side;
            DrawHeader(window, new Rect(left, Margin, size.x - left - Margin, HeaderHeight - Margin));
            DrawPage(window, theme, Rect.MinMaxRect(left, HeaderHeight, size.x - Margin * 0.5f, size.y - Margin));
            Move(window, size, new Rect(0, 0, size.x, HeaderHeight));
            Save();
        }

        private void DrawHeader(PanelWindow window, Rect area)
        {
            float buttons = area.xMax - WindowButton * 2;
            string title = Alone is { } one ? one.Panel.Title : route.Current.Title;
            string about = Alone is { } shown ? PanelCatalog.Description(shown.Id) : AppSections.Description(route.Current.Title);
            window.Text(new Rect(area.x + 2, area.y, buttons - area.x, 24), title, bold: true, growth: 6);
            window.Text(new Rect(area.x - 3, area.y + 22, buttons - area.x, 18), about, opacity: 0.6f);
            bool maximized = settings.Maximized.Value;
            if (window.GlyphButton(new Rect(buttons, area.y, WindowButton, WindowButton), HeaderAction.Maximize, maximized, maximized ? "Restore the window" : "Fill the screen"))
                settings.Maximized.Value = !maximized;
            if (window.GlyphButton(new Rect(buttons + WindowButton, area.y, WindowButton, WindowButton), HeaderAction.Close, false, "Hide the window. The menu key brings it back.")) hide();
        }

        private static Vector2 ScreenPoint => PanelWindow.ScreenArea(new Rect(Event.current.mousePosition, Vector2.zero)).position;

        private void Resize(PanelWindow window, Vector2 size)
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
            if (settings.Maximized.Value || !GUI.enabled) return;
            Vector2 point = e.mousePosition;
            WindowEdge edge = EdgeZones.Hit((point.x, point.y), (size.x, size.y), EdgeReach, CornerReach);
            if (edge == WindowEdge.None) return;
            if (type == EventType.Repaint) PaintEdge(window, size, edge);
            if (type != EventType.MouseDown || e.button != 0) return;
            resizing = edge;
            Grab(control, e);
        }

        private static void PaintEdge(PanelWindow window, Vector2 size, WindowEdge edge)
        {
            const float length = 44, thickness = 3;
            Color color = window.CurrentTheme.Accent;
            if ((edge & (WindowEdge.Left | WindowEdge.Right)) != 0)
                window.Painter.DrawBead(new Rect((edge & WindowEdge.Left) != 0 ? 1 : size.x - thickness - 1, (size.y - length) / 2, thickness, length), color);
            if ((edge & (WindowEdge.Top | WindowEdge.Bottom)) != 0)
                window.Painter.DrawBead(new Rect((size.x - length) / 2, (edge & WindowEdge.Top) != 0 ? 1 : size.y - thickness - 1, length, thickness), color);
        }

        private void Move(PanelWindow window, Vector2 size, Rect handle)
        {
            moveControl = GUIUtility.GetControlID(FocusType.Passive);
            Event e = Event.current;
            EventType type = e.GetTypeForControl(moveControl);
            if (GUIUtility.hotControl == moveControl)
            {
                if (type == EventType.MouseDrag)
                {
                    if (settings.Maximized.Value) Detach(size);
                    Vector2 by = ScreenPoint - grabbedAt;
                    frame = grabbedFrame.Moved(by.x, by.y).Within(Room);
                    saved = false;
                    e.Use();
                }
                else if (type == EventType.MouseUp || e.rawType == EventType.MouseUp || !GUI.enabled) Release(e);
                return;
            }
            if (!GUI.enabled || type != EventType.MouseDown || e.button != 0 || !window.Over(handle)) return;
            if (e.clickCount == 2)
            {
                settings.Maximized.Value = !settings.Maximized.Value;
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
            grabbedAt = ScreenPoint;
            grabbedFrame = frame.Within(Room);
            e.Use();
        }

        private static void Release(Event e)
        {
            GUIUtility.hotControl = 0;
            if (e.type == EventType.MouseUp) e.Use();
        }

        private void Save()
        {
            if (saved || GUIUtility.hotControl != 0 || Event.current.type != EventType.Repaint) return;
            saved = true;
            settings.Frame.Value = frame.Format();
        }
    }
}
