// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class WindowSurface
    {
        private const float LeastContent = 64, GripWidth = 10, GripHeight = 16;
        private int resizeControl;
        private Vector2 resizePointer, resizedBy;
        private Rect resizeStart;
        private bool scrollContent, adjustHeight, opened, resizing;
        private float maxHeight, wantedWidth, heightLimit = float.PositiveInfinity;

        private float LeastHeight => HeaderHeight + LeastContent;

        private float TargetHeight => Expanded ? Mathf.Min(ContentHeight, maxHeight) : HeaderHeight;

        private Rect GripArea => new(rect.width - GripWidth, rect.height - GripHeight, GripWidth, GripHeight);

        internal void ConfigureSize(float screenWidth, float screenHeight)
        {
            rect.width = Mathf.Min(wantedWidth, Mathf.Max(WindowMetrics.NarrowestWindow, screenWidth - 2 * DesktopWindow.Margin));
            maxHeight = Mathf.Min(heightLimit, Mathf.Max(LeastHeight, screenHeight - 2 * DesktopWindow.Margin));
        }

        internal Vector2? Resize(float screenWidth, float screenHeight)
        {
            if (!resizing) return null;
            resizing = resizeControl != 0;
            Vector2 wanted = resizeStart.size + resizedBy, room = new Vector2(screenWidth, screenHeight) - resizeStart.position;
            wantedWidth = Mathf.Max(WindowMetrics.NarrowestWindow, Mathf.Min(wanted.x, Mathf.Min(room.x, WindowMetrics.WidestWindow)));
            heightLimit = Mathf.Max(LeastHeight, Mathf.Min(wanted.y, room.y));
            return resizeStart.position;
        }

        private void ResizeInput()
        {
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Event e = Event.current;
            if (resizeControl != 0 && (!GUI.enabled || e.rawType == EventType.MouseUp || e.type == EventType.Ignore))
            {
                if (GUIUtility.hotControl == resizeControl) GUIUtility.hotControl = 0;
                resizeControl = 0;
            }
            bool over = GUI.enabled && pointerInside && !IsDragging && Expanded && GripArea.Contains(e.mousePosition);
            if (over && e.GetTypeForControl(id) == EventType.MouseDown && e.button == 0)
            {
                resizeControl = GUIUtility.hotControl = id;
                (resizing, resizeStart, resizedBy) = (true, rect, default);
                resizePointer = ScreenArea(new Rect(GripArea.center, Vector2.zero)).position;
                e.Use();
            }
            if (GUIUtility.hotControl != id || resizeControl == 0 || e.type != EventType.MouseDrag) return;
            resizedBy = ScreenArea(new Rect(e.mousePosition, Vector2.zero)).position - resizePointer;
            e.Use();
        }

        private void ResizeGrip()
        {
            if (!Expanded) return;
            Rect area = GripArea;
            DrawGrip(area);
            if (Navigation.Take(area, host.Typing, out int step, ControlRole.Other)) adjustHeight = !adjustHeight;
            if (step == 0) return;
            float by = step * Line;
            if (adjustHeight) heightLimit = Mathf.Max(rect.height + by, LeastHeight);
            else wantedWidth = Mathf.Clamp(rect.width + by, WindowMetrics.NarrowestWindow, WindowMetrics.WidestWindow);
        }
    }
}
