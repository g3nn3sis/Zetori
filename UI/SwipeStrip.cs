// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI
{
    internal sealed class SwipeStrip
    {
        private const float GlideRate = 13f;
        private const float SpeedResponse = 20f;
        private const float FlingSeconds = 0.22f;
        private const float RestDistance = 0.001f;
        private const float EdgeFade = 0.65f;
        private const float EdgeReach = 0.17f;
        private const float EntryColumns = 1.6f;

        private readonly float preferredWidth;
        private readonly float columnGap;
        private readonly float rowGap;
        private int rows;
        private float columnWidth;
        private float rowHeight;
        private int count;
        private float viewWidth;
        private float position;
        private float target;
        private float speed;
        private bool dragging;

        public SwipeStrip(int rows, float columnWidth, float rowHeight, float columnGap, float rowGap)
        {
            this.rows = rows;
            preferredWidth = columnWidth;
            this.columnWidth = columnWidth;
            this.rowHeight = rowHeight;
            this.columnGap = columnGap;
            this.rowGap = rowGap;
        }

        public float ColumnWidth => columnWidth;

        public float RowHeight => rowHeight;

        public float Height => rows * rowHeight + (rows - 1) * rowGap;

        public int Columns => (count + rows - 1) / rows;

        public bool Scrollable => Limit > RestDistance;

        public float Fraction => Limit > 0f ? Easing.Clamp01(target / Limit) : 0f;

        private float Pitch => columnWidth + columnGap;

        private float VisibleColumns => (viewWidth + columnGap) / Pitch;

        private float Limit => viewWidth > 0f ? Math.Max(0f, Columns - VisibleColumns) : 0f;

        public static int RowsIn(float height, float rowHeight, float gap) => Math.Max(1, (int)Math.Round((height + gap) / (rowHeight + gap)));

        public void Fit(float width, float height, int shownRows)
        {
            rows = shownRows;
            Fit(width, height);
        }

        public void Fit(float width, float height)
        {
            int columns = Math.Max(1, (int)Math.Round((width + columnGap) / (preferredWidth + columnGap)));
            columnWidth = (width + columnGap) / columns - columnGap;
            rowHeight = (height + rowGap) / rows - rowGap;
        }

        public void Begin() => count = 0;

        public int Take() => count++;

        public void Enter(bool fromRight)
        {
            dragging = false;
            speed = 0f;
            target = 0f;
            position = fromRight ? -EntryColumns : EntryColumns;
        }

        public void Reset()
        {
            dragging = false;
            speed = 0f;
            target = 0f;
            position = 0f;
        }

        public void Step(float width, float deltaTime)
        {
            viewWidth = width;
            if (dragging) return;
            target = Clamped(target);
            position = Easing.Approach(position, target, GlideRate, deltaTime);
            if (Math.Abs(target - position) < RestDistance) position = target;
        }

        public void Drag(float distance, float deltaTime)
        {
            dragging = true;
            float moved = -distance / Pitch;
            position += moved;
            target = Clamped(position);
            if (deltaTime > 0f) speed = Easing.Approach(speed, moved / deltaTime, SpeedResponse, deltaTime);
        }

        public void Release()
        {
            if (!dragging) return;
            dragging = false;
            target = Clamped((float)Math.Round(position + speed * FlingSeconds));
            speed = 0f;
        }

        public void Advance(int columns) => target = Clamped((float)Math.Round(target) + columns);

        public void Page(int direction) => Advance(direction * Math.Max(1, (int)VisibleColumns));

        public void Seek(float fraction) => target = Easing.Clamp01(fraction) * Limit;

        public void Reveal(int slot)
        {
            int column = slot / rows;
            if (column < target) target = Clamped(column);
            else if (column + 1 > target + VisibleColumns) target = Clamped(column + 1 - VisibleColumns);
        }

        public float AcrossOf(int slot) => (slot / rows - position) * Pitch + columnWidth * 0.5f;

        public float DownOf(int slot) => slot % rows * (rowHeight + rowGap) + rowHeight * 0.5f;

        public float ScaleOf(int slot)
        {
            float center = AcrossOf(slot);
            float inside = Math.Min(center, viewWidth - center) / Pitch;
            return Easing.SmoothStep((inside + EdgeReach) / EdgeFade);
        }

        private float Clamped(float value) => Math.Max(0f, Math.Min(Limit, value));
    }
}
