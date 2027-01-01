// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class WindowSurface
    {
        private static float TrackX(Rect row, float fraction) => row.x + WindowMetrics.HandlePosition(row.width, fraction);

        private float Slide(Rect row, float value, float min, float max, Color? brightness = null)
        {
            float fraction = Mathf.InverseLerp(min, max, value);
            float x = TrackX(row, fraction);
            float? input = DragTrack(row, out bool held);
            if (input.HasValue) value = Mathf.Lerp(min, max, input.Value);
            if (Event.current.type == EventType.Repaint) PaintSlider(row, x, fraction, held, brightness);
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

        public void ProgressBar(float fraction)
        {
            Rect row = Narrow(Reserve(TrackHeight), FieldRoom);
            if (Event.current.type == EventType.Repaint) PaintProgress(row, Mathf.Clamp01(fraction));
        }
    }
}
