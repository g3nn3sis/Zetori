// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI
{
    internal sealed class PanelLayout
    {
        internal const float BottomRow = 100000f;

        private readonly List<PanelId>[] columns;
        private readonly List<(float Top, float Bottom)>[] blocked;
        private readonly float[] floors;
        private readonly bool[] bottomDocked = new bool[(int)PanelId.Count];
        private readonly List<PanelId> order = new List<PanelId>((int)PanelId.Count);
        private readonly bool[] hidden = new bool[(int)PanelId.Count];
        private readonly bool[] wide = new bool[(int)PanelId.Count];

        internal int ColumnCapacity => columns.Length;
        internal int ColumnCount { get; private set; }

        internal PanelLayout(int columnCapacity)
        {
            columns = new List<PanelId>[columnCapacity];
            blocked = new List<(float Top, float Bottom)>[columnCapacity];
            floors = new float[columnCapacity];
            for (int i = 0; i < columnCapacity; i++)
            {
                columns[i] = new List<PanelId>((int)PanelId.Count);
                blocked[i] = new List<(float Top, float Bottom)>();
            }
            ColumnCount = columnCapacity;
        }

        internal void SetHidden(PanelId id, bool hidden) => this.hidden[(int)id] = hidden;

        internal void SetWide(PanelId id) => wide[(int)id] = true;

        internal bool IsBottomDocked(PanelId id) => bottomDocked[(int)id];

        internal void Arrange(int[] columnOf, float[] rowOf)
        {
            for (int i = 0; i < (int)PanelId.Count; i++) bottomDocked[i] = rowOf[i] >= BottomRow;
            foreach (List<PanelId> column in columns) column.Clear();
            for (int i = 0; i < (int)PanelId.Count; i++)
                columns[Math.Max(0, Math.Min(columnOf[i], columns.Length - 1))].Add((PanelId)i);
            foreach (List<PanelId> column in columns)
                column.Sort((a, b) => rowOf[(int)a] != rowOf[(int)b] ? rowOf[(int)a].CompareTo(rowOf[(int)b]) : ((int)a).CompareTo((int)b));
        }

        internal void Fit(int usableColumns)
        {
            ColumnCount = Math.Max(1, Math.Min(usableColumns, columns.Length));
            List<PanelId> last = columns[ColumnCount - 1];
            for (int i = ColumnCount; i < columns.Length; i++)
            {
                if (columns[i].Count == 0) continue;
                last.AddRange(columns[i]);
                columns[i].Clear();
            }
            if (ColumnCount >= 2) MoveWide(last, columns[ColumnCount - 2]);
        }

        private void MoveWide(List<PanelId> from, List<PanelId> to)
        {
            for (int i = 0; i < from.Count;)
            {
                if (!wide[(int)from[i]])
                {
                    i++;
                    continue;
                }
                to.Add(from[i]);
                from.RemoveAt(i);
            }
        }

        internal bool Find(PanelId id, out int column, out int index)
        {
            for (column = 0; column < columns.Length; column++)
            {
                index = IndexOf(columns[column], id);
                if (index >= 0) return true;
            }
            column = -1;
            index = -1;
            return false;
        }

        internal void Lift(PanelId id)
        {
            if (Find(id, out int column, out int index)) columns[column].RemoveAt(index);
        }

        internal void Dock(PanelId id, int column, int slot, PanelId? leader, bool atBottom = false)
        {
            bottomDocked[(int)id] = atBottom;
            List<PanelId> shown = Order(column, leader, atBottom);
            List<PanelId> list = columns[column];
            int index;
            if (slot >= shown.Count) index = atBottom ? list.Count : list.FindLastIndex(other => !bottomDocked[(int)other]) + 1;
            else if (slot <= 0 && !atBottom) index = 0;
            else index = IndexOf(list, shown[Math.Max(0, slot)]);
            list.Insert(index, id);
        }

        internal List<PanelId> Order(int column, PanelId? leader, bool atBottom = false)
        {
            order.Clear();
            List<PanelId> list = columns[column];
            bool leads = leader is PanelId first && !hidden[(int)first] && IndexOf(list, first) >= 0;
            if (leads && !atBottom) order.Add(leader!.Value);
            for (int i = 0; i < list.Count; i++)
            {
                PanelId id = list[i];
                if (!hidden[(int)id] && bottomDocked[(int)id] == atBottom && (!leads || id != leader!.Value)) order.Add(id);
            }
            return order;
        }

        internal IReadOnlyList<PanelId> Stacked(int column) => columns[column];

        internal void Place(PanelId? leader, float[] heights, float gap, float top, float bottom, (int Column, int Index, bool AtBottom, float Height)? opening, float[] placed)
        {
            for (int column = 0; column < ColumnCount; column++)
            {
                blocked[column].Clear();
                floors[column] = top;
            }
            for (int column = 0; column < ColumnCount; column++)
                PlaceFromTop(column, leader, heights, gap, top, OpeningFor(opening, column, false), placed);
            for (int column = 0; column < ColumnCount; column++)
                PlaceFromBottom(column, leader, heights, gap, bottom, OpeningFor(opening, column, true), placed);
        }

        private static (int Index, float Height)? OpeningFor((int Column, int Index, bool AtBottom, float Height)? opening, int column, bool atBottom) =>
            opening is { } slot && slot.Column == column && slot.AtBottom == atBottom ? (slot.Index, slot.Height) : null;

        private void PlaceFromTop(int column, PanelId? leader, float[] heights, float gap, float top, (int Index, float Height)? opening, float[] placed)
        {
            List<PanelId> shown = Order(column, leader);
            float y = top;
            for (int i = 0; i < shown.Count; i++)
            {
                if (opening is { } slot && slot.Index == i) y += slot.Height + gap;
                int id = (int)shown[i];
                y = ClearOf(blocked[column], y, heights[id], gap);
                placed[id] = y;
                if (SpansNext(shown[i], column))
                {
                    blocked[column + 1].Add((y, y + heights[id]));
                    floors[column + 1] = Math.Max(floors[column + 1], y + heights[id] + gap);
                }
                y += heights[id] + gap;
            }
            if (opening is { } end && end.Index >= shown.Count) y += end.Height + gap;
            floors[column] = Math.Max(floors[column], y);
        }

        private void PlaceFromBottom(int column, PanelId? leader, float[] heights, float gap, float bottom, (int Index, float Height)? opening, float[] placed)
        {
            List<PanelId> shown = Order(column, leader, true);
            float y = bottom;
            for (int i = shown.Count; i >= 0; i--)
            {
                if (opening is { } slot && slot.Index == i) y -= slot.Height + gap;
                if (i == 0) break;
                int id = (int)shown[i - 1];
                y = ClearAbove(blocked[column], y - heights[id], heights[id], gap);
                if (SpansNext(shown[i - 1], column)) y = ClearAbove(blocked[column + 1], y, heights[id], gap);
                placed[id] = y;
                y -= gap;
            }
            PushBelowTopStack(column, shown, heights, gap, placed);
        }

        private void PushBelowTopStack(int column, List<PanelId> shown, float[] heights, float gap, float[] placed)
        {
            float minimum = floors[column];
            foreach (PanelId panel in shown)
            {
                int id = (int)panel;
                bool spans = SpansNext(panel, column);
                if (spans) minimum = Math.Max(minimum, floors[column + 1]);
                placed[id] = ClearOf(blocked[column], Math.Max(placed[id], minimum), heights[id], gap);
                minimum = placed[id] + heights[id] + gap;
                if (spans) blocked[column + 1].Add((placed[id], placed[id] + heights[id]));
            }
        }

        private bool SpansNext(PanelId id, int column) => wide[(int)id] && column + 1 < ColumnCount;

        internal int SlotIndex(int column, PanelId? leader, float[] heights, float gap, float edge, float pointerY, bool atBottom = false)
        {
            List<PanelId> shown = Order(column, leader, atBottom);
            if (atBottom) return SlotFromBottom(shown, heights, gap, edge, pointerY);
            float y = edge;
            for (int i = 0; i < shown.Count; i++)
            {
                float height = heights[(int)shown[i]];
                if (pointerY < y + height * 0.5f) return i;
                y += height + gap;
            }
            return shown.Count;
        }

        private static int SlotFromBottom(List<PanelId> shown, float[] heights, float gap, float bottom, float pointerY)
        {
            float y = bottom;
            for (int i = shown.Count - 1; i >= 0; i--)
            {
                float height = heights[(int)shown[i]];
                if (pointerY > y - height * 0.5f) return i + 1;
                y -= height + gap;
            }
            return 0;
        }

        internal static float ClearAbove(IReadOnlyList<(float Top, float Bottom)> blocked, float y, float height, float gap)
        {
            bool moved = true;
            while (moved)
            {
                moved = false;
                for (int i = 0; i < blocked.Count; i++)
                {
                    float above = (float)(blocked[i].Top - gap - height);
                    if (!Overlaps(blocked[i], y, height, gap) || above >= y) continue;
                    y = above;
                    moved = true;
                }
            }
            return y;
        }

        internal static float ClearOf(IReadOnlyList<(float Top, float Bottom)> blocked, float y, float height, float gap)
        {
            bool moved = true;
            while (moved)
            {
                moved = false;
                for (int i = 0; i < blocked.Count; i++)
                {
                    float below = (float)(blocked[i].Bottom + gap);
                    if (!Overlaps(blocked[i], y, height, gap) || below <= y) continue;
                    y = below;
                    moved = true;
                }
            }
            return y;
        }

        private static bool Overlaps((float Top, float Bottom) block, float y, float height, float gap) =>
            y < block.Bottom + gap && y + height + gap > block.Top;

        private static int IndexOf(List<PanelId> list, PanelId id)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] == id) return i;
            return -1;
        }
    }
}
