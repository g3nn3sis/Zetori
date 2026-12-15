// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player.Wardrobe
{
    internal sealed class PreviewCache<TKey, TPreview> where TKey : notnull where TPreview : class
    {
        private readonly int capacity;
        private readonly Func<TPreview, bool> usable;
        private readonly Action<TPreview> release;
        private readonly LinkedList<TKey> order = new LinkedList<TKey>();
        private readonly Dictionary<TKey, (LinkedListNode<TKey> Node, TPreview? Preview)> entries = new Dictionary<TKey, (LinkedListNode<TKey>, TPreview?)>();

        internal PreviewCache(int capacity, Func<TPreview, bool> usable, Action<TPreview> release)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            this.capacity = capacity;
            this.usable = usable;
            this.release = release;
        }

        internal bool TryGet(TKey key, out TPreview? preview)
        {
            preview = null;
            if (!entries.TryGetValue(key, out var entry)) return false;
            if (entry.Preview != null && !usable(entry.Preview))
            {
                Remove(key);
                return false;
            }
            preview = entry.Preview;
            return true;
        }

        internal void Store(TKey key, TPreview? preview)
        {
            if (entries.TryGetValue(key, out var previous))
            {
                if (ReferenceEquals(previous.Preview, preview)) return;
                Remove(key);
            }
            if (entries.Count == capacity) Remove(order.First!.Value);
            entries.Add(key, (order.AddLast(key), preview));
        }

        internal void Clear()
        {
            while (order.First != null) Remove(order.First.Value);
        }

        private void Remove(TKey key)
        {
            var entry = entries[key];
            entries.Remove(key);
            order.Remove(entry.Node);
            if (entry.Preview != null) release(entry.Preview);
        }
    }
}
