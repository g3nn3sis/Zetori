// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Headers;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        internal bool LayoutRow(string name, out Rect? menu)
        {
            Rect area = Reserve(Line), body = area, more = area;
            more.width = Line;
            body.width = Mathf.Max(1, area.width - Line);
            more.x = area.xMax - Line;
            Event e = Event.current;
            bool right = GUI.enabled && e.type == EventType.MouseDown && e.button == 1 && Over(area);
            if (right) e.Use();
            Surface(area);
            bool used = Press(body);
            right |= Navigation.Context;
            Caption(body, name, rowLabel!);
            right |= Press(more);
            if (e.type == EventType.Repaint)
            {
                float level = Highlight(more);
                if (level > 0) skin.DrawPill(Shrunk(more, 2), PanelSkin.WithAlpha(Accent(0.5f), level));
                Color previous = Dim();
                if (host.Glyphs.For(HeaderAction.Menu, false) is { } icon) PaintGlyph(more, icon, Style.Text);
                GUI.color = previous;
            }
            menu = right ? ScreenArea(more) : null;
            return used;
        }
    }
}
