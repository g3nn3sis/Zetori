// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.History.Social
{
    internal static class SessionPins
    {
        private static readonly HashSet<string> pinned = new HashSet<string>(StringComparer.Ordinal);

        internal static bool Contains(string? id) => !string.IsNullOrEmpty(id) && pinned.Contains(id!);

        internal static void Toggle(string? id)
        {
            if (!string.IsNullOrEmpty(id) && !pinned.Add(id!)) pinned.Remove(id!);
        }

        internal static void Clear() => pinned.Clear();
    }
}
