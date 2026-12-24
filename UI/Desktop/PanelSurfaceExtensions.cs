// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Desktop.Workspace;

namespace Zetori.UI.Desktop
{
    internal static class PanelSurfaceExtensions
    {
        public static void HorizontalArea(this IPanelSurface panel, Action draw)
        {
            using var row = panel.Row();
            draw();
        }

        public static void Confirm(this IPanelSurface panel, string title, string message, Action accept) =>
            panel.Confirm(new Confirmation(title, message, accept));

        public static void ConfirmIf(this IPanelSurface panel, bool consequential, string title, string message, Action accept)
        {
            if (consequential) panel.Confirm(title, message, accept);
            else accept();
        }

        public static float AvailableWidth(this IPanelSurface panel) => panel is PanelWindow view ? view.AvailableWidth : 0;

        public static void Separator(this IPanelSurface panel)
        {
            if (panel is PanelWindow view) view.Separator();
        }

        public static void Heading(this IPanelSurface panel, string text)
        {
            if (panel is PanelWindow view) view.Heading(text);
            else panel.Label(text);
        }
    }
}
