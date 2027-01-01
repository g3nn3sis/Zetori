// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class WindowSurface
    {
        internal void Tint(Rect area, Color color, float radius, bool leftwards = false) =>
            Tint(area, color, new Vector4(radius, radius, radius, radius), leftwards);

        internal void Tint(Rect area, Color color, Vector4 radii, bool leftwards = false)
        {
            if (Event.current.type != EventType.Repaint || color.a <= 0 || !QuadBatch.Sees(area)) return;
            Settle();
            GUI.DrawTexture(PixelAligned(area), skin.FadeTexture(leftwards), ScaleMode.StretchToFill, true, 0, GUI.color * color, Vector4.zero, radii);
        }

        internal bool HoldButton(Rect area, string caption)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive, area);
            Event e = Event.current;
            EventType type = e.GetTypeForControl(control);
            if (GUI.enabled && type == EventType.MouseDown && e.button == 0 && Over(area))
            {
                GUIUtility.hotControl = control;
                e.Use();
            }
            bool held = GUIUtility.hotControl == control;
            if (held && (!GUI.enabled || e.rawType == EventType.MouseUp))
            {
                GUIUtility.hotControl = 0;
                held = false;
                if (type == EventType.MouseUp) e.Use();
            }
            if (e.type != EventType.Repaint) return held;
            skin.DrawControl(area, false, Highlight(area));
            Caption(area, caption, flat!);
            return held;
        }
    }
}
