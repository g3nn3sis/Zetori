// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI
{
    internal static class PanelSurfaceExtensions
    {
        internal static void HorizontalArea(this IPanelSurface panel, Action draw)
        {
            using (panel.Row()) draw();
        }
    }
}
