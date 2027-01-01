// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Desktop.Workspace;

namespace Zetori.UI.Desktop
{
    internal static class ControlSurfaceExtensions
    {
        public static void HorizontalArea(this IControlSurface surface, Action draw)
        {
            using var row = surface.Row();
            draw();
        }

        public static void Confirm(this IControlSurface surface, string title, string message, Action accept) =>
            surface.Confirm(new Confirmation(title, message, accept));

        public static void ConfirmIf(this IControlSurface surface, bool consequential, string title, string message, Action accept)
        {
            if (consequential) surface.Confirm(title, message, accept);
            else accept();
        }

        public static float AvailableWidth(this IControlSurface surface) => surface is WindowSurface view ? view.AvailableWidth : 0;
    }
}
