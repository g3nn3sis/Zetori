// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Desktop.Workspace.Docking;

namespace Zetori.UI.Desktop
{
    internal class PanelLayout<T> where T : struct
    {
        public const float BottomRow = 100000f;

        private readonly List<T>[] columns;
        private readonly List<(float Top, float Bottom)>[] blocked;
        private readonly float[] floors;
        private readonly bool[] bottomDocked;
        private readonly List<T> order;
        private readonly List<float> wantedInColumn;
        private readonly bool[] hidden;
        private readonly bool[] wide;
        private readonly T[] ids;
        private readonly Func<T, int> indexOf;

        public int ColumnCapacity => columns.Length;
        public int ColumnCount { get; private set; }

        public PanelLayout(int columnCapacity, int panelCount, Func<T, int> indexOf, Func<int, T> idAt)
        {
            if (columnCapacity < 1) throw new ArgumentOutOfRangeException(nameof(columnCapacity));
            if (panelCount < 0) throw new ArgumentOutOfRangeException(nameof(panelCount));
            this.indexOf = indexOf ?? throw new ArgumentNullException(nameof(indexOf));
            if (idAt == null) throw new ArgumentNullException(nameof(idAt));
            ids = new T[panelCount];
            for (int i = 0; i < panelCount; i++)
            {
                ids[i] = idAt(i);
                if (indexOf(ids[i]) != i) throw new ArgumentException("Panel identifiers must map to their original indices.", nameof(idAt));
            }
            bottomDocked = new bool[panelCount];
            order = new List<T>(panelCount);
            wantedInColumn = new List<float>(panelCount);
            hidden = new bool[panelCount];
            wide = new bool[panelCount];
            columns = new List<T>[columnCapacity];
            blocked = new List<(float Top, float Bottom)>[columnCapacity];
            floors = new float[columnCapacity];
            for (int i = 0; i < columnCapacity; i++)
            {
                columns[i] = new List<T>(panelCount);
                blocked[i] = new List<(float Top, float Bottom)>(panelCount);
            }
            ColumnCount = columnCapacity;
        }

        public void SetHidden(T id, bool hidden) => this.hidden[indexOf(id)] = hidden;

        public void SetWide(T id) => wide[indexOf(id)] = true;

        public bool IsBottomDocked(T id) => bottomDocked[indexOf(id)];

        public void Arrange(int[] columnOf, float[] rowOf)
        {
            foreach (List<T> column in columns) column.Clear();
            for (int i = 0; i < ids.Length; i++)
            {
                bottomDocked[i] = rowOf[i] >= BottomRow;
                List<T> column = columns[Math.Max(0, Math.Min(columnOf[i], columns.Length - 1))];
                int slot = column.Count;
                while (slot > 0 && rowOf[indexOf(column[slot - 1])].CompareTo(rowOf[i]) > 0) slot--;
                column.Insert(slot, ids[i]);
            }
        }

        public void Fit(int usableColumns)
        {
            ColumnCount = Math.Max(1, Math.Min(usableColumns, columns.Length));
            List<T> last = columns[ColumnCount - 1];
            for (int i = ColumnCount; i < columns.Length; i++)
            {
                if (columns[i].Count == 0) continue;
                last.AddRange(columns[i]);
                columns[i].Clear();
            }
            if (ColumnCount >= 2) MoveWide(last, columns[ColumnCount - 2]);
        }

        private void MoveWide(List<T> from, List<T> to)
        {
            for (int i = 0; i < from.Count;)
            {
                if (!wide[indexOf(from[i])])
                {
                    i++;
                    continue;
                }
                to.Add(from[i]);
                from.RemoveAt(i);
            }
        }

        public bool Find(T id, out int column, out int index)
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

        public void Lift(T id)
        {
            if (Find(id, out int column, out int index)) columns[column].RemoveAt(index);
        }

        public void Dock(T id, int column, int slot, T? leader, bool atBottom = false)
        {
            bottomDocked[indexOf(id)] = atBottom;
            List<T> shown = Order(column, leader, atBottom);
            List<T> list = columns[column];
            int index;
            if (slot >= shown.Count)
            {
                index = list.Count;
                if (!atBottom)
                    while (index > 0 && bottomDocked[indexOf(list[index - 1])]) index--;
            }
            else if (slot <= 0 && !atBottom) index = 0;
            else index = IndexOf(list, shown[Math.Max(0, slot)]);
            list.Insert(index, id);
        }

        public List<T> Order(int column, T? leader, bool atBottom = false)
        {
            order.Clear();
            List<T> list = columns[column];
            bool leads = leader is T first && !hidden[indexOf(first)] && IndexOf(list, first) >= 0;
            if (leads && !atBottom) order.Add(leader!.Value);
            for (int i = 0; i < list.Count; i++)
            {
                T id = list[i];
                if (!hidden[indexOf(id)] && bottomDocked[indexOf(id)] == atBottom && (!leads || indexOf(id) != indexOf(leader!.Value))) order.Add(id);
            }
            return order;
        }

        public IReadOnlyList<T> Stacked(int column) => columns[column];

        public void ShareHeights(float[] wanted, float gap, float room, float[] caps)
        {
            for (int i = 0; i < caps.Length; i++) caps[i] = float.PositiveInfinity;
            for (int column = 0; column < ColumnCount; column++)
            {
                wantedInColumn.Clear();
                AddWanted(column, false, wanted);
                if (column > 0) AddWanted(column - 1, true, wanted);
                float cap = HeightShare.Cap(wantedInColumn, gap, room);
                Lower(column, false, cap, caps);
                if (column > 0) Lower(column - 1, true, cap, caps);
            }
        }

        private void AddWanted(int column, bool spanningOnly, float[] wanted)
        {
            foreach (T id in columns[column])
                if (!hidden[indexOf(id)] && (!spanningOnly || SpansNext(id, column))) wantedInColumn.Add(wanted[indexOf(id)]);
        }

        private void Lower(int column, bool spanningOnly, float cap, float[] caps)
        {
            foreach (T id in columns[column])
                if (!spanningOnly || SpansNext(id, column)) caps[indexOf(id)] = Math.Min(caps[indexOf(id)], cap);
        }

        public void Place(T? leader, float[] heights, float gap, float top, float bottom, (int Column, int Index, bool AtBottom, float Height)? opening, float[] placed)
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

        private void PlaceFromTop(int column, T? leader, float[] heights, float gap, float top, (int Index, float Height)? opening, float[] placed)
        {
            List<T> shown = Order(column, leader);
            float y = top;
            for (int i = 0; i < shown.Count; i++)
            {
                if (opening is { } slot && slot.Index == i) y += slot.Height + gap;
                int id = indexOf(shown[i]);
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

        private void PlaceFromBottom(int column, T? leader, float[] heights, float gap, float bottom, (int Index, float Height)? opening, float[] placed)
        {
            List<T> shown = Order(column, leader, true);
            float y = bottom;
            for (int i = shown.Count; i >= 0; i--)
            {
                if (opening is { } slot && slot.Index == i) y -= slot.Height + gap;
                if (i == 0) break;
                int id = indexOf(shown[i - 1]);
                y = ClearAbove(blocked[column], y - heights[id], heights[id], gap);
                if (SpansNext(shown[i - 1], column)) y = ClearAbove(blocked[column + 1], y, heights[id], gap);
                placed[id] = y;
                y -= gap;
            }
            PushBelowTopStack(column, shown, heights, gap, placed);
        }

        private void PushBelowTopStack(int column, List<T> shown, float[] heights, float gap, float[] placed)
        {
            float minimum = floors[column];
            foreach (T panel in shown)
            {
                int id = indexOf(panel);
                bool spans = SpansNext(panel, column);
                if (spans) minimum = Math.Max(minimum, floors[column + 1]);
                placed[id] = ClearOf(blocked[column], Math.Max(placed[id], minimum), heights[id], gap);
                minimum = placed[id] + heights[id] + gap;
                if (spans) blocked[column + 1].Add((placed[id], placed[id] + heights[id]));
            }
        }

        private bool SpansNext(T id, int column) => wide[indexOf(id)] && column + 1 < ColumnCount;

        public int SlotIndex(int column, T? leader, float[] heights, float gap, float edge, float pointerY, bool atBottom = false)
        {
            List<T> shown = Order(column, leader, atBottom);
            if (atBottom) return SlotFromBottom(shown, heights, gap, edge, pointerY);
            float y = edge;
            for (int i = 0; i < shown.Count; i++)
            {
                float height = heights[indexOf(shown[i])];
                if (pointerY < y + height * 0.5f) return i;
                y += height + gap;
            }
            return shown.Count;
        }

        private int SlotFromBottom(List<T> shown, float[] heights, float gap, float bottom, float pointerY)
        {
            float y = bottom;
            for (int i = shown.Count - 1; i >= 0; i--)
            {
                float height = heights[indexOf(shown[i])];
                if (pointerY > y - height * 0.5f) return i + 1;
                y -= height + gap;
            }
            return 0;
        }

        public static float ClearAbove(IReadOnlyList<(float Top, float Bottom)> blocked, float y, float height, float gap)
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

        public static float ClearOf(IReadOnlyList<(float Top, float Bottom)> blocked, float y, float height, float gap)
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

        private int IndexOf(List<T> list, T id)
        {
            for (int i = 0; i < list.Count; i++)
                if (indexOf(list[i]) == indexOf(id)) return i;
            return -1;
        }
    }
}
