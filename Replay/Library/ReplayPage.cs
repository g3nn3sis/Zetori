// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal readonly struct ReplayPage
    {
        internal int Index { get; }
        internal int Size { get; }
        internal int Count { get; }
        internal int Pages { get; }
        internal int First => Index * Size;
        internal int Length => Math.Min(Size, Count - First);

        internal ReplayPage(int index, int size, int count)
        {
            Size = Math.Max(1, size);
            Count = Math.Max(0, count);
            Pages = Count == 0 ? 1 : (Count - 1) / Size + 1;
            Index = Math.Max(0, Math.Min(index, Pages - 1));
        }
    }
}
