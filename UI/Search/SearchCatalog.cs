// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Search
{
    internal sealed class SearchCatalog<T>
    {
        private const int TitleLead = 5;
        private readonly List<SearchEntry<T>> rows = new();

        public void Add(T id, string title, string description, Action<IControlSurface> draw)
        {
            var batch = new List<SearchEntry<T>> { new(id, title, title, Array.Empty<string>(), description ?? "") };
            draw(new SearchSurface<T>(batch, id, title));
            rows.AddRange(batch);
        }

        public SearchEntry<T>[] Find(string query, int limit)
        {
            if (limit < 1 || string.IsNullOrWhiteSpace(query)) return Array.Empty<SearchEntry<T>>();
            string trimmed = query.Trim();
            string[] terms = SearchRank.Terms(trimmed);
            int Rank(SearchEntry<T> entry)
            {
                int score = SearchRank.Of(entry.Label, entry.Title, entry.Help, trimmed, terms);
                return score > 0 && entry.IsTitle ? score + TitleLead : score;
            }
            return (from item in rows
                    let rank = Rank(item)
                    where rank > 0
                    orderby rank descending, item.Label.Length
                    select item).Take(limit).ToArray();
        }
    }
}
