// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class MeasureCache<TKey, TValue> where TKey : notnull
    {
        private readonly Dictionary<TKey, TValue> items = new();
        private readonly int capacity;

        internal MeasureCache(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            this.capacity = capacity;
        }

        internal bool TryGet(TKey key, out TValue value) => items.TryGetValue(key, out value);

        internal void Add(TKey key, TValue value)
        {
            if (items.Count >= capacity && !items.ContainsKey(key)) items.Clear();
            items[key] = value;
        }

        internal void Clear() => items.Clear();
    }
}
