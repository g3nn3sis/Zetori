// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Sections.Controls
{
    internal static class OptionButton
    {
        internal static void Draw(IControlSurface surface, string text, bool chosen, Action pick, bool available = true)
        {
            if (surface is DesktopSurface desktop) desktop.Option(text, chosen, pick, available);
            else surface.Button(text, pick, available && !chosen);
        }
    }
}
