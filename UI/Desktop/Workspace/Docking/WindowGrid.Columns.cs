// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Docking
{
    internal sealed partial class WindowGrid
    {
        private readonly ColumnWidths columns;
        private readonly float[] widths, chosen;
        private readonly List<(float X, float Y, float Width, float Height)> neighbours = new();
        private (float Available, float Standard, bool Right) fitted;
        private int fits, resizing = -1;
        private bool refit = true;

        internal void Arrange(bool snapping, float available, float standard)
        {
            if (carrying >= 0 && (snapping != docked || hidden[carrying] || windows[carrying].FullScreen || context.Carried != windows[carrying]))
                EndCarry(true);
            SwitchMode(snapping);
            if (dragging >= 0 && hidden[dragging])
            {
                if (docked) Restore(true);
                else dragging = -1;
            }
            Resize(available);
            FitLanes(available, standard);
        }

        internal float ColumnWidth(int i)
        {
            int lane = order.LaneOf(i);
            return lane < 0 ? windows[i].Rect.width : order.DisplayWidths[lane];
        }

        internal WindowEdge InnerEdge(int i) => order.LaneOf(i) < order.ColumnCapacity ? WindowEdge.Right : WindowEdge.Left;

        internal bool ColumnIsSet(int i)
        {
            if (order.LaneOf(i) is not (>= 0 and int lane)) return false;
            var (side, column) = order.PlaceOf(lane);
            return columns.IsSet(side, column);
        }

        internal void ResetColumn(int i)
        {
            if (order.LaneOf(i) is not (>= 0 and int lane)) return;
            var (side, column) = order.PlaceOf(lane);
            columns[side, column] = 0;
        }

        private void SwitchMode(bool snapping)
        {
            if (snapping == docked) return;
            if (docked)
                for (int i = 0; i < windows.Length; i++)
                    if (windows[i].Place == null && !fresh && !hidden[i] && !windows[i].FullScreen)
                        windows[i].Place = windows[i].Rect.position;
            Restore(snapping);
        }

        private void FitLanes(float available, float standard)
        {
            var now = (available, standard, context.Docking.AllowRightDocking);
            bool changed = refit || now != fitted;
            for (int lane = 0; lane < widths.Length; lane++)
            {
                var (side, column) = order.PlaceOf(lane);
                float width = columns[side, column];
                changed |= width != chosen[lane];
                chosen[lane] = width;
            }
            bool idle = dragging < 0 && carrying < 0;
            if (changed && order.Folded && idle) ArrangeLanes();
            if (changed || !order.Folded)
                for (int lane = 0; lane < widths.Length; lane++)
                {
                    bool used = order.Stacked(lane).Count > 0 || !idle && lane == origin.Lane;
                    widths[lane] = used && chosen[lane] > 0 ? chosen[lane] : standard;
                }
            int fit = order.ColumnsThatFit(Screen.width / context.Scale, standard);
            fresh |= docked && dragging < 0 && fits > 0 && (fit > fits || now.AllowRightDocking && available != fitted.Available);
            fits = fit;
            fitted = now;
            refit = changed && !idle;
            order.FitColumns(available, widths, standard, now.AllowRightDocking);
        }

        private void Resize(float available)
        {
            resizing = -1;
            for (int i = 0; i < windows.Length; i++)
            {
                PanelWindow window = windows[i];
                if (window.Resizing == WindowEdge.None) continue;
                if (hidden[i] || window.FullScreen) window.FinishResize();
                else
                {
                    resizing = i;
                    if (docked) ResizeColumn(i, window, available);
                    else ResizeWindow(i, window);
                }
            }
        }

        private void ResizeColumn(int i, PanelWindow window, float available)
        {
            int lane = order.LaneOf(i);
            float width = window.ResizeStart.width + ((window.Resizing & WindowEdge.Left) != 0 ? -window.ResizedBy.x : window.ResizedBy.x);
            if (window.ResizeEnded) window.FinishResize();
            if (lane < 0) return;
            float most = Mathf.Min(PanelMetrics.WidestPanel, order.RoomFor(lane, available));
            width = Mathf.Max(PanelMetrics.NarrowestPanel, Mathf.Min(most, width));
            var (side, column) = order.PlaceOf(lane);
            if (width != order.DisplayWidths[lane]) columns[side, column] = width;
        }

        private void ResizeWindow(int i, PanelWindow window)
        {
            float width = Screen.width / context.Scale, height = Screen.height / context.Scale;
            Rect start = window.ResizeStart;
            Vector2 by = window.ResizedBy;
            float left = start.xMin, right = start.xMax, top = start.yMin, bottom = start.yMax;
            float reach = window.ResizesFreely ? 0 : context.Docking.SnapDistance;
            const float leastWidth = PanelMetrics.NarrowestPanel;
            float mostWidth = Mathf.Max(leastWidth, Mathf.Min(PanelMetrics.WidestPanel, width - 2 * Margin));
            float leastHeight = window.LeastHeight, mostHeight = Mathf.Max(leastHeight, height - 2 * Margin);
            if (reach > 0) CollectNeighbours(i);
            if ((window.Resizing & WindowEdge.Left) != 0)
                left = Mathf.Clamp(Snap(left + by.x, true, true), Mathf.Max(0, right - mostWidth), Mathf.Max(0, right - leastWidth));
            if ((window.Resizing & WindowEdge.Right) != 0)
                right = Mathf.Max(left + leastWidth, Mathf.Min(Snap(right + by.x, false, true), Mathf.Min(width, left + mostWidth)));
            if ((window.Resizing & WindowEdge.Top) != 0)
                top = Mathf.Clamp(Snap(top + by.y, true, false), Mathf.Max(0, bottom - mostHeight), Mathf.Max(0, bottom - leastHeight));
            if ((window.Resizing & WindowEdge.Bottom) != 0)
                bottom = Mathf.Max(top + leastHeight, Mathf.Min(Snap(bottom + by.y, false, false), Mathf.Min(height, top + mostHeight)));
            window.FreeWidth = right - left;
            if ((window.Resizing & (WindowEdge.Top | WindowEdge.Bottom)) != 0) window.SetHeight(bottom - top, context.Windows.EdgeResize, true);
            window.Place = new Vector2(left, top);
            if (!window.ResizeEnded) return;
            window.FinishResize();
            if (window.Place is { } place && place != start.position) KeepFree(i, place);

            float Snap(float edge, bool leading, bool horizontal) => SnapMath.Edge(edge, leading, Area(start), horizontal, neighbours,
                (width, height), reach, Gap, Margin);
        }

        private void SnapWindow(int i)
        {
            PanelWindow window = windows[i];
            float reach = context.Docking.SnapDistance;
            if (reach <= 0 || !window.IsDragging || Event.current.alt) return;
            CollectNeighbours(i);
            var (x, y) = SnapMath.Move(Area(window.Rect), neighbours, (Screen.width / context.Scale, Screen.height / context.Scale),
                reach, Gap, Margin);
            window.Shift(x, y);
        }

        private void CollectNeighbours(int except)
        {
            neighbours.Clear();
            for (int i = 0; i < windows.Length; i++)
                if (i != except && !hidden[i] && !windows[i].FullScreen) neighbours.Add(Area(windows[i].Rect));
        }

        private static (float X, float Y, float Width, float Height) Area(Rect rect) => (rect.x, rect.y, rect.width, rect.height);
    }
}
