// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.Workspace.Docking
{
    internal sealed partial class WindowGrid
    {
        private const float Margin = DockingOptions.Margin, Gap = DockingOptions.Gap;
        private const float SnapSeconds = 0.1f;
        private const float VeiledFade = 0.0001f;
        private readonly PanelWindow[] windows;
        private readonly WindowHost context;
        private readonly Func<int, Vector2?> load;
        private readonly Action<int, Vector2?> store;
        private readonly Func<bool> apart;
        private readonly float panelWidth;
        private readonly Vector2[] defaults, velocities;
        private readonly float[] sizes, targets, ranks, wanted, caps;
        private readonly int[] places;
        private readonly bool[] hidden;
        private readonly ColumnLayout order;
        private float fade, previewY;
        private bool docked, fresh;
        private int dragging = -1, front = -1;
        private (int Lane, int Slot, bool Lower, float Size)? hole;
        private (int Lane, int Slot, bool Lower) origin;

        internal WindowGrid(WindowHost host, PanelWindow[] panels, Func<int, Vector2?> read, Action<int, Vector2?> write,
            Func<bool> keepsFreePlaces, ColumnWidths columnWidths, float panelWidth, bool initiallyVisible)
        {
            windows = panels;
            context = host;
            load = read;
            store = write;
            apart = keepsFreePlaces;
            columns = columnWidths;
            this.panelWidth = panelWidth;
            int count = panels.Length;
            order = new(count, count);
            defaults = new Vector2[count];
            velocities = new Vector2[count];
            hidden = new bool[count];
            sizes = new float[count];
            targets = new float[count];
            ranks = new float[count];
            wanted = new float[count];
            caps = new float[count];
            places = new int[count];
            widths = new float[order.ColumnCapacity * 2];
            chosen = new float[widths.Length];
            fade = initiallyVisible ? 1 : 0;
        }

        private Vector2 DockPosition(int lane, float y, PanelWindow window, float size, float width, float height) =>
            new(Mathf.Clamp(order.LaneX(lane, width), 0, Mathf.Max(0, width - size)),
                Mathf.Clamp(y, 0, Mathf.Max(0, height - window.HeaderHeight)));

        private float HeaderHeight => PanelMetrics.Header(context.Theme.FontSize);

        internal bool Present => fade > 0;

        internal bool Busy => dragging >= 0 || carrying >= 0 || resizing >= 0;

        internal float Fade => fade;

        internal Vector2 DefaultPosition(int index) => defaults[index];

        private Vector2 SavedPosition(DockSide side, int column, int row, bool low) =>
            new(ColumnLayout.SavedX(side, column, panelWidth + Gap),
                Margin + row * (HeaderHeight + Gap) + (low ? ColumnLayout.BottomRow : 0));

        internal void SetDefault(int index, int column, int row) =>
            defaults[index] = SavedPosition(DockSide.Left, column, row, false);

        internal void Open(int index) => front = index;

        internal void Hand(int from, int to)
        {
            order.Replace(from, to);
            SetVisible(from, false);
            SetVisible(to, true);
            if (docked) Persist();
            else if (windows[to].Place is { } place) KeepFree(to, place);
        }

        private void KeepFree(int i, Vector2 place)
        {
            (windows[i].Place, windows[i].Placed) = (place, true);
            if (!apart()) store(i, place);
        }

        internal void RaisePending()
        {
            if (front >= 0 && IsVisible(front)) windows[front].BringToFront();
            front = -1;
            for (int i = 0; i < windows.Length; i++)
                if (IsVisible(i) && windows[i].Pinned) windows[i].BringToFront();
        }

        internal bool IsVisible(int i) => !hidden[i];

        internal void SetVisible(int i, bool value)
        {
            refit |= hidden[i] == value;
            hidden[i] = !value;
            order.SetHidden(i, !value);
        }

        internal void Reset()
        {
            EndCarry(true);
            columns.Clear();
            for (int i = 0; i < windows.Length; i++)
            {
                (windows[i].Place, windows[i].Placed) = (null, false);
                store(i, null);
            }
            Restore(docked);
        }

        internal void Restore(bool snapping)
        {
            dragging = -1;
            hole = null;
            docked = snapping;
            fresh = refit = true;
            if (!docked)
                for (int i = 0; i < windows.Length; i++) windows[i].Place ??= load(i) ?? defaults[i];
            ArrangeLanes();
        }

        private void ArrangeLanes()
        {
            for (int i = 0; i < windows.Length; i++)
            {
                Vector2 home = Home(i);
                places[i] = LaneOf(home);
                ranks[i] = home.y;
            }
            order.Arrange(places, ranks);
            if (docked && dragging >= 0) order.Lift(dragging);
        }

        private Vector2 Home(int i) => (docked ? null : windows[i].Place) ?? load(i) ?? defaults[i];

        private int LaneOf(Vector2 home)
        {
            var (side, column) = ColumnLayout.SavedPlace(home.x, panelWidth + Gap);
            return order.Lane(side, column);
        }

        internal void Reveal(bool visible, float dt)
        {
            if (context.Veiled) fade = VeiledFade;
            else fade = WindowReveal.Advance(fade, visible, dt * context.Theme.AnimationSpeed, context.Theme.ReducedMotion);
        }

        private void Persist()
        {
            refit = true;
            for (int lane = 0; lane < widths.Length; lane++)
            {
                var (side, column) = order.PlaceOf(lane);
                IReadOnlyList<int> stack = order.Stacked(lane);
                for (int row = 0; row < stack.Count; row++)
                {
                    int id = stack[row];
                    if (!windows[id].Placed || !apart()) (windows[id].Place, windows[id].Placed) = (null, false);
                    store(id, SavedPosition(side, column, row, order.IsBottomDocked(id)));
                }
                if (stack.Count == 0 && columns.IsSet(side, column)) columns[side, column] = 0;
            }
        }

        private (int Lane, int Slot, bool Lower, float Size) DropTarget(Rect rect, float width, float height) =>
            order.DropTarget(rect.center.x, rect.y, rect.height, width, height, sizes);

        internal void Tick(float dt)
        {
            float width = Screen.width / context.Scale;
            float height = Screen.height / context.Scale;
            int held = AnimateWindows(dt);
            UpdateDrag(held, width, height);
            previewY = order.PlaceWithPreview(sizes, Margin, height - Margin, hole, targets);
            PositionWindows(held, width, height, dt);
            fresh = false;
        }

        internal void ShareHeights()
        {
            if (!docked) return;
            for (int i = 0; i < windows.Length; i++) wanted[i] = windows[i].WantedHeight;
            order.ShareHeights(wanted, Screen.height / context.Scale - 2 * Margin, hole is { } opening ? (opening.Lane, opening.Size) : null, caps);
            for (int i = 0; i < windows.Length; i++)
                if (i != dragging) windows[i].LimitHeight(caps[i]);
        }

        private int AnimateWindows(float dt)
        {
            int held = -1;
            for (int i = 0; i < windows.Length; i++)
            {
                windows[i].Animate(dt);
                sizes[i] = windows[i].Rect.height;
                if (windows[i].IsDragging && !hidden[i]) held = i;
            }
            return held;
        }

        private void UpdateDrag(int held, float width, float height)
        {
            if (held != dragging)
            {
                if (dragging >= 0)
                {
                    if (docked)
                    {
                        var drop = DropTarget(windows[dragging].Rect, width, height);
                        order.Dock(dragging, drop.Lane, drop.Slot, drop.Lower);
                        Persist();
                    }
                    else KeepFree(dragging, windows[dragging].Rect.position);
                }
                dragging = held;
                hole = null;
                if (held >= 0 && docked)
                {
                    origin = order.Find(held);
                    order.Lift(held);
                }
            }
            if (!docked || context.Landing != null) hole = null;
            else if (held >= 0) hole = DropTarget(windows[held].Rect, width, height);
            else hole = Pulled is { } tab ? DropTarget(tab.Area, width, height) : null;
        }

        private void PositionWindows(int held, float width, float height, float dt)
        {
            if (held >= 0) velocities[held] = default;
            float step = dt * context.Theme.AnimationSpeed;
            for (int lane = 0; lane < widths.Length; lane++)
            {
                IReadOnlyList<int> stack = order.Stacked(lane);
                for (int row = 0; row < stack.Count; row++)
                {
                    int id = stack[row];
                    if (hidden[id] || id == held) continue;
                    PanelWindow window = windows[id];
                    Vector2 target;
                    if (docked && !window.FullScreen) target = DockPosition(lane, targets[id], window, window.Rect.width, width, height);
                    else
                    {
                        target = window.FullScreen ? new Vector2(Margin, Margin) : Home(id);
                        if (target.x >= ColumnLayout.RightEdge) target.x = width - (target.x - ColumnLayout.RightEdge) - window.Rect.width;
                        if (target.y >= ColumnLayout.BottomRow) target.y = targets[id];
                        target.x = Mathf.Clamp(target.x, 0, Mathf.Max(0, width - window.Rect.width));
                        target.y = Mathf.Clamp(target.y, 0, Mathf.Max(0, height - window.Rect.height));
                    }
                    bool follows = resizing >= 0 && (docked || id == resizing);
                    if (follows && docked)
                    {
                        velocities[id].x = 0;
                        window.SetPosition(new Vector2(target.x, window.Rect.y));
                    }
                    if (fresh || follows && !docked || window.ReduceMotion)
                    {
                        velocities[id] = default;
                        window.SetPosition(target);
                    }
                    else
                    {
                        window.SetPosition(Vector2.SmoothDamp(window.Rect.position, target, ref velocities[id],
                            SnapSeconds, Mathf.Infinity, step));
                    }
                }
            }
        }

        internal void Draw(Action<IPanelSurface>[] content)
        {
            int mover = dragging >= 0 ? dragging : Pulled?.Index ?? -1;
            bool preview = mover >= 0 && context.Landing == null && Event.current.type == EventType.Repaint;
            if (preview && !docked && Pulled is { } tab) windows[mover].DrawPreview(tab.Area);
            if (preview && hole is { } hint)
            {
                PanelWindow moving = windows[mover];
                float size = order.DisplayWidths[hint.Lane];
                Vector2 corner = DockPosition(hint.Lane, previewY, moving, size, Screen.width / context.Scale, Screen.height / context.Scale);
                moving.DrawPreview(new Rect(corner, new Vector2(size, hint.Size)));
            }
            QuadBatch.Scope? shadows = null;
            try
            {
                for (int i = 0; i < windows.Length; i++)
                {
                    if (hidden[i]) continue;
                    PanelWindow window = windows[i];
                    Rect area = window.Rect;
                    float visibility = window.ReduceMotion || context.Veiled ? 1 : WindowReveal.Of(fade,
                        area.x * context.Scale / Screen.width, area.y * context.Scale / Screen.height);
                    if (visibility <= 0) continue;
                    window.Draw(content[i], visibility);
                    shadows ??= window.Together();
                    if (window.Dragged && !docked) SnapWindow(i);
                    window.Dragged = false;
                }
            }
            finally { shadows?.Dispose(); }
        }
    }
}
