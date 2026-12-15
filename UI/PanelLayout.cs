// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI
{
    internal sealed class PanelLayout : PanelLayout<PanelId>
    {
        internal PanelLayout(int columnCapacity)
            : base(columnCapacity, (int)PanelId.Count, id => (int)id, index => (PanelId)index)
        {
        }
    }
}
