// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class WindowSurface
    {
        private const float FaderRail = 0.55f;

        internal float Fader(Rect area, float value, float min, float max, Color color)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive, area);
            Event e = Event.current;
            EventType type = e.GetTypeForControl(control);
            bool started = GUI.enabled && type == EventType.MouseDown && e.button == 0 && Over(area);
            if (started) GUIUtility.hotControl = control;
            bool held = GUIUtility.hotControl == control;
            float reach = KnobSize / 2, foot = area.yMax - reach, room = Mathf.Max(1, area.height - KnobSize);
            if (held && (!GUI.enabled || e.rawType == EventType.MouseUp || type == EventType.Ignore))
            {
                GUIUtility.hotControl = 0;
                held = false;
                if (type == EventType.MouseUp) e.Use();
            }
            else if (started || held && type == EventType.MouseDrag)
            {
                value = Mathf.Lerp(min, max, (foot - e.mousePosition.y) / room);
                GUI.changed = true;
                e.Use();
            }
            if (e.type == EventType.Repaint) PaintFader(area, foot - room * Mathf.InverseLerp(min, max, value), held, color);
            return value;
        }

        private void PaintFader(Rect area, float y, bool held, Color color)
        {
            Color previous = Dim();
            using (skin.Together())
            {
                Rect rail = skin.Snapped(new Rect(area.center.x - TrackThickness / 2, area.y, TrackThickness, area.height));
                skin.DrawBead(rail, new Color(0, 0, 0, FaderRail));
                skin.DrawBead(Rect.MinMaxRect(rail.x, y, rail.xMax, rail.yMax), color);
                bool hover = GUI.enabled && Over(area);
                float growth = Ease(held ? 1 : hover ? 0.6f : 0, 1 / KnobGrowthSpeed) * KnobGrowth, pixel = UnitsPerPixel;
                float side = Matched(KnobSize + growth, rail.width);
                Rect knob = skin.Snapped(new Rect(rail.x - (side - rail.width) / 2, y - side / 2, side, side));
                skin.DrawDisc(new Rect(knob.x - pixel, knob.y, side + pixel * 2, side + pixel * 2), KnobShade);
                skin.DrawDisc(knob, Color.white);
            }
            GUI.color = previous;
        }
    }
}
