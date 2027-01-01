// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class WindowSurface
    {
        private const float RingThickness = 2;

        internal void PaintMark(string group, MarkStyle look, float radius = 0)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!current.Marks.TryGetValue(group, out SlideMark mark)) current.Marks.Add(group, mark = new SlideMark());
            mark.Step(ControlDelta, Time.frameCount, ReduceMotion);
            Show(mark, look, radius);
        }

        internal void AimMark(string group, int key, Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!current.Marks.TryGetValue(group, out SlideMark mark)) current.Marks.Add(group, mark = new SlideMark());
            mark.Aim(key, area.xMin, area.yMin, area.xMax, area.yMax);
        }

        private void Show(SlideMark mark, MarkStyle look, float radius)
        {
            if (mark.Level <= 0) return;
            Rect area = AreaOf(mark);
            Color previous = Dim(mark.Level);
            switch (look)
            {
                case MarkStyle.Line:
                    skin.DrawBead(area, Style.Accent);
                    break;
                case MarkStyle.Ring:
                    Ring(area, Style.Accent, RingThickness, radius);
                    break;
                default:
                    skin.DrawSelection(area);
                    break;
            }
            GUI.color = previous;
        }

        private static Rect AreaOf(SlideMark mark) => Rect.MinMaxRect(mark.Area.Left, mark.Area.Top, mark.Area.Right, mark.Area.Bottom);

        private Rect Thumb(Rect track, int selected, int count, out float level)
        {
            int index = switchNumber++;
            while (current.Thumbs.Count <= index) current.Thumbs.Add(new SlideMark());
            SlideMark mark = current.Thumbs[index];
            mark.Step(ControlDelta, Time.frameCount, ReduceMotion);
            float width = track.width / count, left = track.x + width * selected;
            if (selected >= 0) mark.Aim(selected, left, track.y, left + width, track.yMax);
            level = mark.Level;
            return AreaOf(mark);
        }
    }
}
