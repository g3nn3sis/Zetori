// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player.Wardrobe
{
    internal sealed class WardrobeFilter<T>
    {
        private readonly Dictionary<string, List<T>> groups = new Dictionary<string, List<T>>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> categories = new List<string>();
        private readonly List<T> wearing = new List<T>();
        private string query = string.Empty;

        internal IReadOnlyList<string> Categories => categories;
        internal IReadOnlyList<T> Wearing => wearing;
        internal bool Searching => query.Length > 0;

        internal IReadOnlyList<T> Items(string category) => groups[category];

        internal void Reset(string search)
        {
            query = search.Trim();
            foreach (List<T> group in groups.Values) group.Clear();
            categories.Clear();
            wearing.Clear();
        }

        internal void Add(T item, string name, string category, bool equipped)
        {
            if (Searching && name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 &&
                category.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) return;
            if (!groups.TryGetValue(category, out List<T> group))
            {
                group = new List<T>();
                groups.Add(category, group);
            }
            if (group.Count == 0) categories.Add(category);
            group.Add(item);
            if (equipped) wearing.Add(item);
        }

        internal void Sort(Comparison<T> compare)
        {
            categories.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string category in categories) groups[category].Sort(compare);
            wearing.Sort(compare);
        }
    }
}
