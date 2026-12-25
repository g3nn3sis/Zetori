// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Docking
{
    internal sealed class ColumnLayout
    {
        internal const float BottomRow = 100000;
        internal const float RightEdge = 100000;
        private const float BottomThreshold = 0.5f;
        private const float Rounding = 0.01f;
        private const float Margin = DockingOptions.Margin;
        private const float Gap = DockingOptions.Gap;
        private readonly List<int>[] lanes;
        private readonly List<int> visible = new();
        private readonly List<float> wantedInLane = new();
        private readonly HashSet<int> lower = new();
        private readonly HashSet<int> muted = new();
        private readonly int panelCount;

        internal ColumnLayout(int columnCapacity, int panelCount)
        {
            if (columnCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(columnCapacity));
            if (panelCount < 0) throw new ArgumentOutOfRangeException(nameof(panelCount));
            this.panelCount = panelCount;
            lanes = new List<int>[columnCapacity * 2];
            for (int lane = 0; lane < lanes.Length; lane++) lanes[lane] = new List<int>();
            DisplayWidths = new float[lanes.Length];
            LeftColumns = RightColumns = columnCapacity;
        }

        internal int ColumnCapacity => lanes.Length / 2;

        internal int LeftColumns { get; private set; }

        internal int RightColumns { get; private set; }

        internal float[] DisplayWidths { get; }

        internal bool Folded { get; private set; }

        internal IReadOnlyList<int> Stacked(int lane) => lanes[lane];

        internal bool IsBottomDocked(int panel) => lower.Contains(panel);

        internal void SetHidden(int panel, bool value)
        {
            if (value) muted.Add(panel);
            else muted.Remove(panel);
        }

        internal static int SavedColumn(float offset, float stride)
        {
            const float previousWidth = 200;
            if (stride == PanelMetrics.DefaultWidth + Gap && offset % stride != 0 && offset % (previousWidth + Gap) == 0)
                return (int)(offset / (previousWidth + Gap));
            return (int)Math.Round(offset / stride);
        }

        internal static (DockSide Side, int Column) SavedPlace(float x, float stride)
        {
            DockSide side = x >= RightEdge ? DockSide.Right : DockSide.Left;
            float offset = x - Margin - (side == DockSide.Right ? RightEdge : 0);
            return (side, SavedColumn(offset, stride));
        }

        internal static float SavedX(DockSide side, int column, float stride) =>
            Margin + column * stride + (side == DockSide.Right ? RightEdge : 0);

        internal int Lane(DockSide side, int column) =>
            Math.Max(0, Math.Min(column, ColumnCapacity - 1)) + (side == DockSide.Right ? ColumnCapacity : 0);

        internal (DockSide Side, int Column) PlaceOf(int lane) =>
            lane < ColumnCapacity ? (DockSide.Left, lane) : (DockSide.Right, lane - ColumnCapacity);

        internal float LaneX(int lane, float screen)
        {
            bool right = lane >= ColumnCapacity;
            float x = Margin;
            for (int n = right ? ColumnCapacity : 0; n < lane; n++) x += DisplayWidths[n] + Gap;
            return right ? screen - x - DisplayWidths[lane] : x;
        }

        internal int ColumnsThatFit(float width, float panelWidth)
        {
            float available = width - 2 * Margin;
            return Math.Max(1, Math.Min(ColumnCapacity, (int)((available + Gap) / (panelWidth + Gap) + 0.00001f)));
        }

        internal (int Lane, int Slot, bool Lower, float Size) DropTarget(float centerX, float top, float size,
            float screen, float height, float[] sizes)
        {
            int lane = LaneAt(centerX, screen);
            bool low = top + size / 2 > height * BottomThreshold;
            float edge = low ? height - Margin : Margin;
            return (lane, Slot(lane, low, low ? top + size : top, edge, sizes), low, size);
        }

        private int LaneAt(float x, float screen)
        {
            int left = Nearest(0, LeftColumns, x), right = Nearest(ColumnCapacity, RightColumns, screen - x);
            if (right < 0) return Math.Max(0, left);
            if (left < 0 || Covers(right, screen - x)) return right;
            return Covers(left, x) || x <= screen / 2 ? left : right;
        }

        private int Nearest(int first, int count, float distance)
        {
            float end = Margin;
            for (int n = 0; n < count; n++)
            {
                end += DisplayWidths[first + n] + Gap;
                if (distance < end) return first + n;
            }
            return first + count - 1 >= first ? first + count - 1 : -1;
        }

        private bool Covers(int lane, float distance)
        {
            if (!InUse(lane)) return false;
            float end = Margin;
            for (int n = lane < ColumnCapacity ? 0 : ColumnCapacity; n <= lane; n++) end += DisplayWidths[n] + Gap;
            return distance < end;
        }

        internal int Beside(int lane, int direction, float screen)
        {
            int best = lane;
            float from = Center(lane), nearest = float.PositiveInfinity;
            for (int n = 0; n < lanes.Length; n++)
            {
                bool left = n < ColumnCapacity;
                if (left ? n >= LeftColumns : n - ColumnCapacity >= RightColumns) continue;
                float center = Center(n), distance = (center - from) * direction;
                if (distance <= 0 || distance >= nearest) continue;
                if (RightColumns > 0 && LeftColumns > 0 && !InUse(n) && center <= screen / 2 != left) continue;
                (best, nearest) = (n, distance);
            }
            return best;

            float Center(int n) => LaneX(n, screen) + DisplayWidths[n] / 2;
        }

        internal float RoomFor(int lane, float available) =>
            available + Gap - Span(0, Used(0)) - Span(ColumnCapacity, Used(ColumnCapacity)) + DisplayWidths[lane];

        internal void Arrange(int[] places, float[] ranks)
        {
            LeftColumns = RightColumns = ColumnCapacity;
            Folded = false;
            lower.Clear();
            foreach (var lane in lanes) lane.Clear();
            foreach (int panel in Enumerable.Range(0, panelCount).OrderBy(id => ranks[id]))
            {
                if (ranks[panel] >= BottomRow) lower.Add(panel);
                lanes[Math.Max(0, Math.Min(places[panel], lanes.Length - 1))].Add(panel);
            }
        }

        internal void FitColumns(float available, float[] widths, float standard, bool right)
        {
            int left = Used(0), other = right ? Used(ColumnCapacity) : 0;
            if (left + other == 0) left = 1;
            while (!Shrink(available, widths, standard, left, other) && left + other > 1)
            {
                if (left == 1 && other == 1) other = 0;
                else if (other >= left) other--;
                else left--;
            }
            float used = Span(0, left) + Span(ColumnCapacity, other);
            int leftRoom = Extend(0, left, available - used, widths);
            int rightRoom = right ? Extend(ColumnCapacity, other, available - used, widths) : 0;
            Fold(leftRoom, rightRoom);
        }

        private bool InUse(int lane)
        {
            foreach (int panel in lanes[lane])
                if (!muted.Contains(panel)) return true;
            return false;
        }

        private int Used(int first)
        {
            for (int n = ColumnCapacity; n > 0; n--)
                if (InUse(first + n - 1)) return n;
            return 0;
        }

        private float Span(int first, int count)
        {
            float total = 0;
            for (int n = 0; n < count; n++) total += DisplayWidths[first + n] + Gap;
            return total;
        }

        private bool Shrink(float available, float[] widths, float standard, int left, int other)
        {
            float total = -Gap, floor = -Gap;
            for (int lane = 0; lane < lanes.Length; lane++)
            {
                DisplayWidths[lane] = widths[lane];
                if (!Counts(lane)) continue;
                total += DisplayWidths[lane] + Gap;
                floor += Floor(lane) + Gap;
            }
            if (total <= available + Rounding) return true;
            if (floor > available + Rounding)
            {
                if (left + other == 1) DisplayWidths[left == 1 ? 0 : ColumnCapacity] = Math.Max(1, available);
                return false;
            }
            float keep = (available - floor) / (total - floor);
            for (int lane = 0; lane < lanes.Length; lane++)
                if (Counts(lane)) DisplayWidths[lane] = Floor(lane) + (DisplayWidths[lane] - Floor(lane)) * keep;
            return true;

            bool Counts(int lane) => lane < ColumnCapacity ? lane < left : lane - ColumnCapacity < other;

            float Floor(int lane) => Math.Min(DisplayWidths[lane], standard);
        }

        private int Extend(int first, int count, float room, float[] widths)
        {
            for (; count < ColumnCapacity && widths[first + count] <= room + Rounding; count++)
                room -= widths[first + count] + Gap;
            return count;
        }

        private void Fold(int left, int right)
        {
            LeftColumns = left;
            RightColumns = right;
            for (int n = Math.Max(1, left); n < ColumnCapacity; n++) Merge(n, Math.Max(1, left) - 1);
            for (int n = right; n < ColumnCapacity; n++)
                Merge(ColumnCapacity + n, right > 0 ? ColumnCapacity + right - 1 : Math.Max(1, left) - 1);
        }

        private void Merge(int from, int to)
        {
            if (lanes[from].Count == 0) return;
            Folded = true;
            lanes[to].AddRange(lanes[from]);
            lanes[from].Clear();
        }

        internal (int Lane, int Slot, bool Lower) Find(int panel)
        {
            bool low = lower.Contains(panel);
            int lane = LaneOf(panel);
            return lane < 0 ? (-1, 0, false) : (lane, Order(lane, low).IndexOf(panel), low);
        }

        internal int LaneOf(int panel)
        {
            for (int lane = 0; lane < lanes.Length; lane++)
                if (lanes[lane].Contains(panel)) return lane;
            return -1;
        }

        internal void Step(int panel, int down)
        {
            var (lane, slot, low) = Find(panel);
            int next = slot + down;
            if (next >= 0 && next < Order(lane, low).Count) Dock(panel, lane, next, low);
            else if (low && next < 0) Dock(panel, lane, int.MaxValue, false);
            else if (!low && next > 0) Dock(panel, lane, 0, true);
        }

        internal void Replace(int from, int to)
        {
            Lift(to);
            if (lower.Contains(from)) lower.Add(to);
            else lower.Remove(to);
            foreach (var lane in lanes)
                if (lane.IndexOf(from) is >= 0 and int place) lane.Insert(place, to);
        }

        internal void Lift(int panel)
        {
            foreach (var lane in lanes)
                if (lane.Remove(panel)) break;
        }

        internal void Dock(int panel, int lane, int place, bool atBottom)
        {
            Lift(panel);
            if (atBottom) lower.Add(panel);
            else lower.Remove(panel);
            var shown = Order(lane, atBottom);
            var list = lanes[lane];
            int insert = place < shown.Count ? list.IndexOf(shown[Math.Max(0, place)]) :
                shown.Count > 0 ? list.IndexOf(shown[shown.Count - 1]) + 1 : atBottom ? list.Count : 0;
            list.Insert(insert, panel);
        }

        internal List<int> Order(int lane, bool atBottom)
        {
            visible.Clear();
            foreach (int panel in lanes[lane])
                if (!muted.Contains(panel) && lower.Contains(panel) == atBottom) visible.Add(panel);
            return visible;
        }

        private int Slot(int lane, bool bottom, float pointer, float edge, float[] sizes)
        {
            var items = Order(lane, bottom);
            int slot = bottom ? items.Count : 0;
            for (int n = 0; n < items.Count; n++)
            {
                float size = sizes[items[bottom ? slot - 1 : slot]];
                if ((pointer - edge) * (bottom ? -1 : 1) < size / 2) break;
                edge += (size + Gap) * (bottom ? -1 : 1);
                slot += bottom ? -1 : 1;
            }
            return slot;
        }

        internal void ShareHeights(float[] wanted, float room, (int Lane, float Size)? reserved, float[] caps)
        {
            for (int lane = 0; lane < lanes.Length; lane++)
            {
                wantedInLane.Clear();
                foreach (int panel in lanes[lane])
                    if (!muted.Contains(panel)) wantedInLane.Add(wanted[panel]);
                float taken = reserved is { } gap && gap.Lane == lane ? gap.Size + Gap : 0;
                float cap = HeightShare.Cap(wantedInLane, Gap, room - taken);
                foreach (int panel in lanes[lane]) caps[panel] = cap;
            }
        }

        internal float PlaceWithPreview(float[] heights, float top, float bottom,
            (int Lane, int Slot, bool Lower, float Size)? opening, float[] output)
        {
            float preview = top;
            for (int lane = 0; lane < lanes.Length; lane++)
            {
                float floor = top;
                for (int pass = 0; pass < 2; pass++)
                {
                    bool down = pass == 1;
                    bool reserved = false;
                    var sequence = Order(lane, down);
                    float cursor = down ? bottom : top;
                    for (int n = 0; n <= sequence.Count; n++)
                    {
                        int boundary = down ? sequence.Count - n : n;
                        if (opening is { } hole && hole.Lane == lane && hole.Lower == down && hole.Slot == boundary)
                        {
                            reserved = true;
                            preview = down ? cursor - hole.Size : cursor;
                            cursor += (down ? -1 : 1) * (hole.Size + Gap);
                        }
                        if (n == sequence.Count) break;
                        int panel = sequence[down ? boundary - 1 : boundary];
                        if (down) cursor -= heights[panel];
                        output[panel] = cursor;
                        cursor += down ? -Gap : heights[panel] + Gap;
                    }
                    if (!down) floor = cursor;
                    else if ((reserved || sequence.Count > 0) && cursor + Gap < floor)
                    {
                        float shift = floor - cursor - Gap;
                        if (reserved) preview += shift;
                        foreach (int panel in sequence) output[panel] += shift;
                    }
                }
            }
            return preview;
        }
    }
}
