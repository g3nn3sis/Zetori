// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Headers
{
    internal struct HeaderFit
    {
        internal bool Menu, Close, Maximize, Pin;

        internal readonly int Count => (Menu ? 1 : 0) + (Close ? 1 : 0) + (Maximize ? 1 : 0) + (Pin ? 1 : 0);
    }
}
