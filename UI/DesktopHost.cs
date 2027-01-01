// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Icons;

namespace Zetori.UI
{
    internal static class DesktopHost
    {
        internal static readonly DesktopMenus Instance = new DesktopMenus();

        internal static DesktopSurface Create(float width, string title, IconGlyph glyph) =>
            new DesktopSurface(width, title, Instance, IconLibrary.Graphic(glyph));

        internal static void ApplyText(GUIStyle style, Theme theme)
        {
            style.font = GUI.skin.label.font;
            style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = theme.Text;
        }
    }
}
