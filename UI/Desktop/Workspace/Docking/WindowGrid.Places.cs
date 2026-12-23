// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Docking
{
    internal sealed partial class WindowGrid
    {
        private const float CarryStep = 10;
        private int carrying = -1;
        private Vector2? carriedFrom;

        internal (int Index, Rect Area)? Pulled { get; set; }

        internal void MoveTo(int i, Vector2 place)
        {
            if (!docked)
            {
                EndCarry(true);
                KeepFree(i, place);
            }
            else (windows[i].Place, windows[i].Placed) = (place, true);
        }

        internal void Land(int i, Rect area)
        {
            float width = Screen.width / context.Scale, height = Screen.height / context.Scale;
            if (docked)
            {
                var drop = DropTarget(area, width, height);
                order.Dock(i, drop.Lane, drop.Slot, drop.Lower);
                Persist();
                return;
            }
            MoveTo(i, new Vector2(Mathf.Clamp(area.x, 0, Mathf.Max(0, width - area.width)),
                Mathf.Clamp(area.y, 0, Mathf.Max(0, height - area.height))));
        }

        internal void BeginCarry(int i)
        {
            EndCarry(true);
            carrying = i;
            context.Carried = windows[i];
            origin = order.Find(i);
            carriedFrom = windows[i].Place;
            Open(i);
        }

        internal void CarryBy(int across, int down)
        {
            if (carrying < 0) return;
            float width = Screen.width / context.Scale, height = Screen.height / context.Scale;
            if (docked)
            {
                if (down != 0) order.Step(carrying, down);
                var (lane, slot, low) = order.Find(carrying);
                int next = across != 0 ? order.Beside(lane, across, width) : lane;
                if (next != lane) order.Dock(carrying, next, slot, low);
                return;
            }
            PanelWindow window = windows[carrying];
            Vector2 place = Home(carrying);
            if (place.x >= ColumnLayout.RightEdge || place.y >= ColumnLayout.BottomRow) place = window.Rect.position;
            window.Place = new Vector2(Mathf.Clamp(place.x + across * CarryStep, 0, Mathf.Max(0, width - window.Rect.width)),
                Mathf.Clamp(place.y + down * CarryStep, 0, Mathf.Max(0, height - window.Rect.height)));
        }

        internal void EndCarry(bool keep)
        {
            if (carrying < 0) return;
            int i = carrying;
            carrying = -1;
            context.Carried = null;
            PanelWindow window = windows[i];
            bool moved = docked ? order.Find(i) != origin : window.Place != carriedFrom;
            if (!moved) return;
            if (keep)
            {
                if (docked) Persist();
                else if (window.Place is { } place) KeepFree(i, place);
            }
            else if (docked)
            {
                ArrangeLanes();
                refit = true;
            }
            else window.Place = carriedFrom;
        }
    }
}
