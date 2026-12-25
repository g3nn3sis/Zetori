// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Workspace.Docking;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Layouts;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float EdgeReach = 4, EdgePixels = 5, CornerReach = 2.5f;
        private const float EdgeLine = 3.5f, EdgeFadeSeconds = 0.12f;
        private const WindowEdge Across = WindowEdge.Left | WindowEdge.Right;
        private int resizeControl;
        private Vector2 resizePointer;
        private bool scrollContent, adjustHeight, fixedHeight, settle, opened;
        private float maxHeight, tallest;
        private float heightLimit = float.PositiveInfinity;
        private float? exactHeight;
        private WindowEdge edges, grip, litEdges;
        private float edgeLevel;

        internal bool FullScreen { get; set; }

        internal bool Pinned { get; set; }

        internal float FreeWidth { get; set; }

        internal Vector2? Place { get; set; }

        internal bool Placed { get; set; }

        internal float LeastHeight => HeaderHeight + HeightShare.LeastContent;

        internal float? OwnHeight => exactHeight ?? (float.IsPositiveInfinity(heightLimit) ? (float?)null : heightLimit);

        internal bool HasOwnHeight => OwnHeight != null;

        internal WindowEdge Resizing { get; private set; }

        internal Rect ResizeStart { get; private set; }

        internal Vector2 ResizedBy { get; private set; }

        internal bool ResizeEnded { get; private set; }

        internal bool ResizesFreely { get; private set; }

        internal void ResetSize(float width)
        {
            FreeWidth = width;
            exactHeight = null;
            heightLimit = float.PositiveInfinity;
            State.Scroll = default;
        }

        internal void Restore(in PanelSnapshot state, bool exact)
        {
            Pinned = state.Pinned;
            Placed = state.Free != null;
            Place = state.Free is { } free ? new Vector2(free.X, free.Y) : null;
            ResetSize(state.Width);
            SetHeight(state.Height, exact, true);
        }

        internal void SetHeight(float? value, bool exact, bool follow = false)
        {
            exactHeight = exact ? value : null;
            heightLimit = exact ? float.PositiveInfinity : value ?? float.PositiveInfinity;
            settle |= follow && exact;
        }

        internal void ConfigureSize(float width, bool free, WindowEdge draggable, WindowEdge corner)
        {
            rect.width = width;
            (edges, grip) = (draggable, corner);
            tallest = Mathf.Max(LeastHeight, Screen.height / host.Scale - 2 * DockingOptions.Margin);
            fixedHeight = FullScreen || free && exactHeight != null;
            if (!FullScreen && free) tallest = Mathf.Min(tallest, exactHeight is { } exact ? Mathf.Max(LeastHeight, exact) : heightLimit);
            maxHeight = tallest;
        }

        internal float WantedHeight => HeightWithin(tallest);

        internal void LimitHeight(float cap) => maxHeight = FullScreen ? tallest : Mathf.Min(tallest, Mathf.Max(LeastHeight, cap));

        internal void FinishResize() => (Resizing, ResizeEnded) = (WindowEdge.None, false);

        internal void LetGo()
        {
            gesture.End(false);
            FinishResize();
        }

        private float TargetHeight => HeightWithin(maxHeight);

        private float HeightWithin(float most) => !Expanded && !FullScreen ? HeaderHeight :
            fixedHeight ? most : Mathf.Min(ContentHeight, most);

        private Rect GripArea => new((grip & WindowEdge.Left) != 0 ? 0 : rect.width - 10, rect.height - 16, 10, 16);

        private WindowEdge EdgeAt(Vector2 point)
        {
            if (edges == WindowEdge.None) return WindowEdge.None;
            float reach = Mathf.Max(EdgeReach, EdgePixels / host.Scale);
            WindowEdge hit = EdgeZones.Hit((point.x, point.y), (drawnSize.x, drawnSize.y), reach, reach * CornerReach) & edges;
            if (!Expanded) hit &= Across;
            return (edges & WindowEdge.Bottom) == 0 && point.y <= HeaderHeight ? WindowEdge.None : hit;
        }

        private void ResizeInput()
        {
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Event e = Event.current;
            if (resizeControl != 0 && (Resizing == WindowEdge.None || grip == WindowEdge.None || !GUI.enabled ||
                e.rawType == EventType.MouseUp || e.type == EventType.Ignore))
            {
                if (GUIUtility.hotControl == resizeControl) GUIUtility.hotControl = 0;
                resizeControl = 0;
                ResizeEnded = true;
            }
            WindowEdge over = GUI.enabled && pointerInside && !IsDragging ? EdgeAt(e.mousePosition) : WindowEdge.None;
            if (over != WindowEdge.None) pointerInside = false;
            if (e.type == EventType.Repaint) LightEdges(resizeControl != 0 ? Resizing & edges : Pointer.Held ? WindowEdge.None : over);
            if (over == WindowEdge.None && Expanded && GripArea.Contains(e.mousePosition)) over = grip;
            if (GUI.enabled && over != WindowEdge.None && e.GetTypeForControl(id) == EventType.MouseDown && e.button == 0)
            {
                resizeControl = GUIUtility.hotControl = id;
                BeginResize(over, false);
                bool centred = over == grip && (grip & WindowEdge.Bottom) != 0 && !host.Windows.EdgeResize;
                Vector2 held = centred ? new Vector2(rect.width - 5, rect.height - 8) : e.mousePosition;
                resizePointer = ScreenArea(new Rect(held, Vector2.zero)).position;
                e.Use();
            }
            if (GUIUtility.hotControl != id || resizeControl == 0 || e.type != EventType.MouseDrag) return;
            ResizedBy = ScreenArea(new Rect(e.mousePosition, Vector2.zero)).position - resizePointer;
            ResizesFreely = e.alt;
            e.Use();
        }

        private void BeginResize(WindowEdge sides, bool free)
        {
            Resizing = sides;
            ResizeStart = rect;
            ResizedBy = default;
            ResizeEnded = false;
            ResizesFreely = free;
        }

        private void ResizeGrip()
        {
            if (grip == WindowEdge.None || !Expanded) return;
            Rect area = GripArea;
            DrawGrip(area);
            bool column = (grip & WindowEdge.Bottom) == 0;
            if (Navigation.Take(area, host.Typing, out int step, ControlRole.Other) && !column)
                adjustHeight = !adjustHeight;
            if (step == 0) return;
            float by = step * Line;
            if (column)
            {
                BeginResize(grip, true);
                ResizedBy = new Vector2(grip == WindowEdge.Left ? -by : by, 0);
                ResizeEnded = true;
            }
            else if (adjustHeight)
                SetHeight(Mathf.Max(rect.height + by, LeastHeight), host.Windows.EdgeResize);
            else FreeWidth = Mathf.Clamp(rect.width + by, PanelMetrics.NarrowestPanel, PanelMetrics.WidestPanel);
        }

        private void LightEdges(WindowEdge now)
        {
            if (now != WindowEdge.None) litEdges = now;
            float target = now != WindowEdge.None ? 1 : 0;
            edgeLevel = ReduceMotion ? target : Easing.MoveTowards(edgeLevel, target, ControlDelta / EdgeFadeSeconds);
        }

        private void PaintEdges()
        {
            if (edgeLevel <= 0 || Event.current.type != EventType.Repaint) return;
            float inset = Style.CornerRadius + 1, top = grip == edges ? HeaderHeight : inset;
            float tall = rect.height - top - inset, wide = rect.width - 2 * inset;
            Color previous = PanelSkin.Tint(PanelSkin.WithAlpha(Accent(0.5f), edgeLevel));
            if ((litEdges & WindowEdge.Left) != 0) Line(new Rect(0, top, EdgeLine, tall));
            if ((litEdges & WindowEdge.Right) != 0) Line(new Rect(rect.width - EdgeLine, top, EdgeLine, tall));
            if ((litEdges & WindowEdge.Top) != 0) Line(new Rect(inset, 0, wide, EdgeLine));
            if ((litEdges & WindowEdge.Bottom) != 0) Line(new Rect(inset, rect.height - EdgeLine, wide, EdgeLine));
            GUI.color = previous;

            void Line(Rect area) => skin.DrawSolid(PixelAligned(area), Color.white);
        }
    }
}
