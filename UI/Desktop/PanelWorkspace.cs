// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop
{
    internal sealed class PanelWorkspace
    {
        private readonly float PanelWidth;
        private readonly float Margin;
        private readonly float Gap;
        private float ColumnPitch => PanelWidth + Gap;
        private float RowPitch => Panel.HeaderHeight + Gap;
        private const float PositionSmoothTime = 0.1f;
        private const float PanelRevealSeconds = 0.34f;
        private const float MaximumStagger = 0.22f;
        private const float HideSpeed = 1.7f;
        private const float RevealSpan = PanelRevealSeconds + MaximumStagger;

        private readonly PanelHost host;
        private readonly Panel[] panels;
        private readonly PanelLayout<int> layout;
        private readonly int[] columnOf;
        private readonly float[] rowOf;
        private readonly float[] heights;
        private readonly Vector2[] freePositions;
        private readonly Vector2[] velocities;
        private readonly bool[] visible;
        private readonly bool[] wide;
        private readonly bool[] detached;
        private readonly bool[] dropped;
        private readonly Vector2[] defaults;
        private readonly float[] stackedY;
        private readonly Func<int, string?> read;
        private readonly Action<int, string> write;
        private int? floating;
        private int? raised;
        private int fittedColumns = int.MaxValue;
        private int originColumn;
        private int originIndex;
        private bool originBottom;
        private bool slotBottom;
        private int slotColumn;
        private int slotIndex;
        private bool placed;
        private bool placeInstantly;
        private float stepTime;
        private float revealClock = RevealSpan;

        private float Width => Screen.width / host.Scale;
        private float Height => Screen.height / host.Scale;
        public bool Present => revealClock > 0f;
        public bool Snapping { get; private set; }

        public PanelWorkspace(PanelHost host, Panel[] panels, Func<int, string?> read, Action<int, string> write,
            float panelWidth, float margin = 8f, float gap = 6f, bool initiallyVisible = true)
        {
            if (panels.Length == 0 || panelWidth <= 0f || gap < 0f || margin < 0f) throw new ArgumentException("Invalid panel grid.");
            this.host = host;
            this.panels = panels;
            this.read = read;
            this.write = write;
            PanelWidth = panelWidth;
            Margin = margin;
            Gap = gap;
            if (!initiallyVisible) revealClock = 0f;
            int count = panels.Length;
            layout = new PanelLayout<int>(count, count, i => i, i => i);
            columnOf = new int[count];
            rowOf = new float[count];
            heights = new float[count];
            freePositions = new Vector2[count];
            velocities = new Vector2[count];
            visible = new bool[count];
            wide = new bool[count];
            detached = new bool[count];
            dropped = new bool[count];
            defaults = new Vector2[count];
            stackedY = new float[count];
            for (int i = 0; i < count; i++)
            {
                visible[i] = true;
                SetDefault(i, 0, i);
            }
            Restore(true);
        }

        public void SetDefault(int index, int column, int row, bool bottom = false)
        {
            defaults[index] = new Vector2(Margin + column * ColumnPitch, (bottom ? PanelLayout<int>.BottomRow : Margin) + row * RowPitch);
        }

        public void SetWide(int index)
        {
            wide[index] = true;
            layout.SetWide(index);
        }

        public void SetDetached(int index) => detached[index] = true;

        public void Restore(bool snapping)
        {
            Snapping = snapping;
            Restore();
        }

        private void Restore()
        {
            for (int i = 0; i < panels.Length; i++)
            {
                Vector2 point = PositionFormat.TryParse(read(i) ?? string.Empty, out Vector2 saved) ? saved : defaults[i];
                freePositions[i] = point;
                columnOf[i] = Mathf.RoundToInt((point.x - Margin) / ColumnPitch);
                rowOf[i] = point.y;
                dropped[i] = false;
            }
            layout.Arrange(columnOf, rowOf);
            for (int i = 0; i < panels.Length; i++)
                if (detached[i]) layout.Lift(i);
            floating = null;
        }

        public void Reset()
        {
            for (int i = 0; i < panels.Length; i++) write(i, string.Empty);
            Restore();
        }

        public void SetVisible(int index, bool value, bool openOnShow = true)
        {
            if (value && !visible[index] && openOnShow) Open(index);
            visible[index] = value;
            layout.SetHidden(index, !value);
        }

        public void Open(int index)
        {
            panels[index].Expanded = true;
            raised = index;
        }

        public void Reveal(bool show, float dt)
        {
            revealClock = Mathf.MoveTowards(revealClock, show ? RevealSpan : 0f, dt * host.Speed * (show ? 1f : HideSpeed));
        }

        private float RevealOf(int index)
        {
            Rect area = panels[index].Rect;
            float spread = Mathf.Clamp01((area.x / Mathf.Max(1f, Width) + area.y / Mathf.Max(1f, Height)) * 0.5f);
            return Mathf.Clamp01((revealClock - spread * MaximumStagger) / PanelRevealSeconds);
        }

        public float Presence
        {
            get
            {
                float t = Mathf.Clamp01(revealClock / PanelRevealSeconds);
                return t * t * (3f - 2f * t);
            }
        }

        public void Tick(float dt, bool snapping, int? leader = null, float? topEdge = null, float? bottomEdge = null)
        {
            placeInstantly = !placed;
            stepTime = dt * host.Speed;
            placed = true;
            for (int i = 0; i < panels.Length; i++)
            {
                panels[i].Animate(dt);
                heights[i] = panels[i].Rect.height;
            }
            if (snapping != Snapping)
            {
                Snapping = snapping;
                if (snapping) Restore();
                else CaptureFreePositions();
            }
            float top = topEdge ?? Margin;
            float bottom = bottomEdge ?? Height - Margin;
            if (snapping) PlaceSnapped(leader, top, bottom);
            else PlaceFree(topEdge ?? 0f);
            for (int i = 0; i < panels.Length; i++)
                if (detached[i]) PositionDetached(i, top, bottom);
        }

        public void Draw(Action<IPanelSurface>[] content)
        {
            for (int i = 0; i < panels.Length; i++)
            {
                if (!visible[i]) continue;
                panels[i].Draw(content[i], RevealOf(i));
                if (!panels[i].IsDragging) continue;
                panels[i].ClampToScreen();
                if (detached[i]) dropped[i] = true;
            }
        }

        public void RaisePending()
        {
            if (raised is not int front) return;
            panels[front].BringToFront();
            raised = null;
        }

        private void Save(int index, Vector2 point) => write(index, PositionFormat.Format(point));

        private void PositionDetached(int index, float top, float bottom)
        {
            Panel panel = panels[index];
            if (panel.IsDragging) return;
            Rect area = panel.Rect;
            Vector2 target = string.IsNullOrEmpty(read(index))
                ? new Vector2(Width - area.width - Margin, top)
                : freePositions[index];
            if (dropped[index]) target = area.position;
            target.x = Mathf.Clamp(target.x, 0f, Mathf.Max(0f, Width - area.width));
            target.y = Mathf.Clamp(target.y, top, Mathf.Max(top, bottom - area.height));
            panel.SetPosition(target);
            if (!dropped[index]) return;
            dropped[index] = false;
            StoreFreePosition(index);
        }

        private void CaptureFreePositions()
        {
            floating = null;
            for (int i = 0; i < panels.Length; i++)
                if (!detached[i] && visible[i]) StoreFreePosition(i);
        }

        private void StoreFreePosition(int index)
        {
            freePositions[index] = panels[index].Rect.position;
            Save(index, freePositions[index]);
        }

        private void PlaceSnapped(int? leader, float top, float bottom)
        {
            int usableColumns = Mathf.FloorToInt((Width - Margin + Gap) / ColumnPitch);
            if (usableColumns > fittedColumns && floating == null) Restore();
            fittedColumns = usableColumns;
            layout.Fit(usableColumns);
            TrackFloating(leader, top, bottom);
            (int, int, bool, float)? opening = null;
            if (floating is int dragged) opening = (slotColumn, slotIndex, slotBottom, heights[dragged]);
            layout.Place(leader, heights, Gap, top, bottom, opening, stackedY);
            for (int column = 0; column < layout.ColumnCount; column++) GlideColumn(column);
        }

        private void GlideColumn(int column)
        {
            float x = Margin + column * ColumnPitch;
            IReadOnlyList<int> stack = layout.Stacked(column);
            for (int i = 0; i < stack.Count; i++)
            {
                int id = stack[i];
                if (visible[id]) Glide(id, new Vector2(x, stackedY[id]));
            }
        }

        private void PlaceFree(float minimumY)
        {
            int? dragged = DraggedPanel();
            if (floating is int released && dragged != released) StoreFreePosition(released);
            floating = dragged;
            for (int i = 0; i < panels.Length; i++)
            {
                if (detached[i] || !visible[i]) continue;
                if (floating == i) velocities[i] = Vector2.zero;
                else Glide(i, FreeTarget(i, minimumY));
            }
        }

        private void Glide(int index, Vector2 target)
        {
            Panel panel = panels[index];
            if (placeInstantly)
            {
                velocities[index] = Vector2.zero;
                panel.SetPosition(target);
                return;
            }
            panel.SetPosition(Vector2.SmoothDamp(panel.Rect.position, target, ref velocities[index], PositionSmoothTime, Mathf.Infinity, stepTime));
        }

        private Vector2 FreeTarget(int index, float minimumY)
        {
            Rect target = panels[index].Rect;
            target.position = new Vector2(freePositions[index].x, Mathf.Max(freePositions[index].y, minimumY));
            return host.ClampToScreen(target).position;
        }

        private void TrackFloating(int? leader, float top, float bottom)
        {
            int? dragged = DraggedPanel();
            if (floating is int released && dragged != floating) Dock(released, leader);
            if (dragged is int lifted && floating == null) Lift(lifted);
            if (floating is not int id) return;
            Rect rect = panels[id].Rect;
            bool wide = this.wide[id];
            float anchorX = wide ? rect.x + PanelWidth * 0.5f : rect.center.x;
            int lastColumn = wide ? Mathf.Max(0, layout.ColumnCount - 2) : layout.ColumnCount - 1;
            slotColumn = Mathf.Clamp(Mathf.FloorToInt((anchorX - Margin + Gap * 0.5f) / ColumnPitch), 0, lastColumn);
            slotBottom = rect.center.y > Height * 0.5f;
            slotIndex = slotBottom
                ? layout.SlotIndex(slotColumn, leader, heights, Gap, bottom, rect.yMax + Gap * 0.5f, true)
                : layout.SlotIndex(slotColumn, leader, heights, Gap, top, rect.y - Gap * 0.5f);
        }

        private int? DraggedPanel()
        {
            for (int i = 0; i < panels.Length; i++)
                if (!detached[i] && panels[i].IsDragging && visible[i]) return i;
            return null;
        }

        private void Lift(int id)
        {
            layout.Find(id, out originColumn, out originIndex);
            originBottom = layout.IsBottomDocked(id);
            layout.Lift(id);
            floating = id;
            velocities[id] = Vector2.zero;
        }

        private void Dock(int id, int? leader)
        {
            floating = null;
            layout.Dock(id, Mathf.Min(slotColumn, layout.ColumnCount - 1), slotIndex, leader, slotBottom);
            layout.Find(id, out int column, out int index);
            if (column != originColumn || index != originIndex || slotBottom != originBottom) SaveLayout();
        }

        private void SaveLayout()
        {
            for (int column = 0; column < layout.ColumnCapacity; column++)
            {
                IReadOnlyList<int> stacked = layout.Stacked(column);
                for (int row = 0; row < stacked.Count; row++)
                {
                    float edge = layout.IsBottomDocked(stacked[row]) ? PanelLayout<int>.BottomRow : 0f;
                    Save(stacked[row], new Vector2(Margin + column * ColumnPitch, edge + Margin + row * RowPitch));
                }
            }
        }
    }
}
