// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Search
{
    internal sealed class SearchCatalog<T>
    {
        private readonly List<SearchEntry<T>> rows = new();

        public void Add(T id, string title, string description, Action<IPanelSurface> draw)
        {
            var batch = new List<SearchEntry<T>> { new(id, title, title, Array.Empty<string>(), description ?? "") };
            draw(new SearchSurface<T>(batch, id, title));
            rows.AddRange(batch);
        }

        public SearchEntry<T>[] Find(string query, int limit)
        {
            if (limit < 1 || string.IsNullOrWhiteSpace(query)) return Array.Empty<SearchEntry<T>>();
            string trimmed = query.Trim();
            var terms = trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            int Rank(SearchEntry<T> entry)
            {
                const StringComparison comparison = StringComparison.OrdinalIgnoreCase;
                int score = entry.IsPanel ? 5 : 0;
                foreach (var word in terms)
                {
                    int start = entry.Label.IndexOf(word, comparison);
                    if (start >= 0) score += start == 0 || char.IsWhiteSpace(entry.Label[start - 1]) ? 30 : 20;
                    else if (entry.Title.IndexOf(word, comparison) >= 0) score += 10;
                    else if (entry.Help.IndexOf(word, comparison) >= 0) score += 4;
                    else return 0;
                }
                return entry.Label.StartsWith(trimmed, comparison) ? score + 60 : score;
            }
            return (from item in rows
                    let rank = Rank(item)
                    where rank > 0
                    orderby rank descending, item.Label.Length
                    select item).Take(limit).ToArray();
        }
    }
}
