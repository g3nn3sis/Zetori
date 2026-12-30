// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Search
{
    internal static class SearchRank
    {
        internal const int InLabel = 20;
        private const int WordStart = 30, InTitle = 10, InHelp = 4, Leading = 60;

        internal static string[] Terms(string query) => query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        internal static int Of(string label, string title, string help, string query, string[] terms)
        {
            const StringComparison comparison = StringComparison.OrdinalIgnoreCase;
            int score = 0;
            foreach (string word in terms)
            {
                int start = label.IndexOf(word, comparison);
                if (start >= 0) score += start == 0 || char.IsWhiteSpace(label[start - 1]) ? WordStart : InLabel;
                else if (title.IndexOf(word, comparison) >= 0) score += InTitle;
                else if (help.IndexOf(word, comparison) >= 0) score += InHelp;
                else return 0;
            }
            return label.StartsWith(query, comparison) ? score + Leading : score;
        }
    }
}
