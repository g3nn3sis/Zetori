// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules.Rounds
{
    internal sealed class RoundRecord<T>
    {
        private readonly List<(T Item, int Round)> entries = new List<(T Item, int Round)>();

        public IEnumerable<T> Items => entries.Select(entry => entry.Item).Distinct();

        public bool Contains(T item) => Count(item) > 0;

        public int Count(T item) => entries.Count(entry => EqualityComparer<T>.Default.Equals(entry.Item, item));

        public void Add(T item, int round) => entries.Add((item, round));

        public bool AddOnce(T item, int round)
        {
            if (Contains(item))
                return false;
            Add(item, round);
            return true;
        }

        public bool Remove(T item) => entries.RemoveAll(entry => EqualityComparer<T>.Default.Equals(entry.Item, item)) > 0;

        public IReadOnlyList<T> RemoveFrom(int round)
        {
            var removed = entries.Where(entry => entry.Round >= round).Select(entry => entry.Item).Distinct().ToList();
            entries.RemoveAll(entry => entry.Round >= round);
            return removed;
        }

        public void Clear() => entries.Clear();
    }
}
