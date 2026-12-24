// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared
{
    internal sealed class LruCache<TKey, TValue> where TKey : notnull
    {
        private readonly int capacity;
        private readonly Action<TValue> evicted;
        private readonly LinkedList<(TKey Key, TValue Value)> order = new LinkedList<(TKey Key, TValue Value)>();
        private readonly Dictionary<TKey, LinkedListNode<(TKey Key, TValue Value)>> entries = new Dictionary<TKey, LinkedListNode<(TKey Key, TValue Value)>>();

        internal LruCache(int capacity, Action<TValue> evicted)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            this.capacity = capacity;
            this.evicted = evicted;
        }

        internal int Count => entries.Count;

        internal bool TryGet(TKey key, out TValue value)
        {
            if (!entries.TryGetValue(key, out var node))
            {
                value = default!;
                return false;
            }
            Touch(node);
            value = node.Value.Value;
            return true;
        }

        internal void Set(TKey key, TValue value)
        {
            if (entries.TryGetValue(key, out var node))
            {
                TValue previous = node.Value.Value;
                node.Value = (key, value);
                Touch(node);
                if (!ReferenceEquals(previous, value)) evicted(previous);
                return;
            }
            if (entries.Count == capacity) Evict(order.First!);
            entries.Add(key, order.AddLast((key, value)));
        }

        internal bool Remove(TKey key)
        {
            if (!entries.TryGetValue(key, out var node)) return false;
            Evict(node);
            return true;
        }

        internal void Clear()
        {
            while (order.First != null) Evict(order.First);
        }

        private void Touch(LinkedListNode<(TKey Key, TValue Value)> node)
        {
            order.Remove(node);
            order.AddLast(node);
        }

        private void Evict(LinkedListNode<(TKey Key, TValue Value)> node)
        {
            entries.Remove(node.Value.Key);
            order.Remove(node);
            evicted(node.Value.Value);
        }
    }
}
