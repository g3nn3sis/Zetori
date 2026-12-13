// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI
{
    internal sealed class PanelFolds
    {
        private readonly HashSet<string> open = new HashSet<string>(StringComparer.Ordinal);

        internal bool IsOpen(string title) => open.Contains(title);

        internal void Flip(string title)
        {
            if (!open.Remove(title)) open.Add(title);
        }

        internal void Open(string title) => open.Add(title);

        internal void Clear() => open.Clear();
    }
}
