// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Search
{
    internal sealed class SearchCatalog<T>
    {
        private const int LabelPrefixScore = 60;
        private const int WordStartScore = 30;
        private const int LabelScore = 20;
        private const int TitleScore = 10;
        private const int HelpScore = 4;
        private const int PanelBonus = 5;
        private static readonly char[] Spaces = { ' ' };

        private readonly List<SearchEntry<T>> entries = new List<SearchEntry<T>>();

        private readonly SearchSurface<T> surface;

        public SearchCatalog() => surface = new SearchSurface<T>(entries);

        public void Add(T id, string title, string description, Action<IPanelSurface> draw)
        {
            entries.Add(new SearchEntry<T>(id, title, title, description, string.Empty, true));
            surface.Begin(id, title);
            draw(surface);
        }

        public SearchEntry<T>[] Find(string query, int limit)
        {
            string[] words = query.ToLowerInvariant().Split(Spaces, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return Array.Empty<SearchEntry<T>>();
            string whole = string.Join(" ", words);
            return entries
                .Select(entry => (Entry: entry, Score: Score(entry, words, whole)))
                .Where(match => match.Score > 0)
                .OrderByDescending(match => match.Score)
                .ThenBy(match => match.Entry.Label.Length)
                .Take(limit)
                .Select(match => match.Entry)
                .ToArray();
        }

        private static int Score(SearchEntry<T> entry, string[] words, string whole)
        {
            string label = entry.Label.ToLowerInvariant();
            string title = entry.Title.ToLowerInvariant();
            string help = entry.Help.ToLowerInvariant();
            int score = label.StartsWith(whole, StringComparison.Ordinal) ? LabelPrefixScore : 0;
            foreach (string word in words)
            {
                int found = WordScore(word, label, title, help);
                if (found == 0) return 0;
                score += found;
            }
            return entry.IsPanel ? score + PanelBonus : score;
        }

        private static int WordScore(string word, string label, string title, string help)
        {
            int at = label.IndexOf(word, StringComparison.Ordinal);
            if (at == 0 || (at > 0 && label[at - 1] == ' ')) return WordStartScore;
            if (at > 0) return LabelScore;
            if (title.Contains(word)) return TitleScore;
            return help.Contains(word) ? HelpScore : 0;
        }
    }
}
