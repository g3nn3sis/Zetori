// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private static float TrackX(Rect row, float fraction) => row.x + PanelMetrics.HandlePosition(row.width, fraction);

        private float Slide(Rect row, float value, float min, float max, Color? brightness = null)
        {
            float fraction = Mathf.InverseLerp(min, max, value);
            float x = TrackX(row, fraction);
            float? input = DragTrack(row, out bool held);
            if (input.HasValue) value = Mathf.Lerp(min, max, input.Value);
            if (Event.current.type != EventType.Repaint) return value;
            if (Style.Gloss) PaintGlossSlider(row, x, fraction, held, brightness);
            else
            {
                Rect inside = Groove(row, held, brightness.HasValue ? 10 : TrackThickness);
                if (brightness.HasValue) skin.DrawBrightness(inside, brightness.Value);
                else skin.DrawSolid(new Rect(inside.x, inside.y, x - inside.x, inside.height), Accent(fraction));
                Knob(row, x, held);
            }
            return value;
        }

        private bool holdsTrack;

        private float? DragTrack(Rect row, out bool held)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive, row);
            Event input = Event.current;
            EventType type = input.GetTypeForControl(control);
            bool started = GUI.enabled && type == EventType.MouseDown && input.button == 0 && Over(row);
            if (started) GUIUtility.hotControl = control;
            held = holdsTrack = GUIUtility.hotControl == control;
            if (!held) return null;
            if (!GUI.enabled || input.rawType == EventType.MouseUp || type == EventType.Ignore)
            {
                GUIUtility.hotControl = 0;
                held = holdsTrack = false;
                if (type == EventType.MouseUp) input.Use();
                return null;
            }
            if (!started && type != EventType.MouseDrag) return null;
            float fraction = Mathf.InverseLerp(TrackX(row, 0), TrackX(row, 1), input.mousePosition.x);
            GUI.changed = true;
            input.Use();
            return fraction;
        }

        private Rect Groove(Rect row, bool held, float height, bool interactive = true)
        {
            var area = new Rect(row.x, row.center.y - height / 2, row.width, height);
            bool hovered = interactive && GUI.enabled && Over(row);
            Color previous = Dim();
            skin.DrawControl(area, false, held || hovered ? HoverAlpha : 0);
            GUI.color = previous;
            return Shrunk(area, 2);
        }

        private void Knob(Rect row, float x, bool held)
        {
            float width = Mathf.Min(row.width, PanelMetrics.HandleWidth);
            var knob = new Rect(x - width / 2, row.y + 1, width, row.height - 2);
            bool hover = GUI.enabled && Over(row);
            float growth = Ease(held ? KnobDragGrowth : hover ? KnobHoverGrowth : 0, 1 / KnobGrowthSpeed);
            Color previous = Dim();
            skin.DrawControlGlow(knob, 0.35f + growth);
            skin.DrawControl(knob, false, 0.45f + growth * PressedAlpha);
            GUI.color = previous;
        }

        public void ProgressBar(float fraction)
        {
            Rect row = Narrow(Reserve(TrackHeight), FieldRoom);
            if (Event.current.type != EventType.Repaint) return;
            if (Style.Gloss)
            {
                PaintGlossProgress(row, Mathf.Clamp01(fraction));
                return;
            }
            Rect inner = Groove(row, false, TrackThickness, false);
            float amount = Mathf.Clamp01(fraction);
            if (!(amount > 0)) return;
            inner.width *= amount;
            Color previous = Dim();
            try
            {
                skin.DrawSolid(inner, Accent(amount));
                if (!ReduceMotion && amount < 1)
                    skin.DrawShimmer(inner, Mathf.Repeat(Time.unscaledTime * Style.AnimationSpeed / ShimmerSeconds, 1));
            }
            finally { GUI.color = previous; }
        }
    }
}
