// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Headers
{
    internal sealed class HeaderState
    {
        internal string? Badge;
        internal bool AlwaysMenu, OffersMenu, Close, MayClose, Maximize, Maximized, Pin, Pinned;

        internal bool Used => Badge != null || AlwaysMenu || OffersMenu || Close || Maximize || Pin;
    }
}
