// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal sealed class ReplayQuery : IComparer<ReplayEntry>
    {
        private string search = string.Empty;
        private string[] terms = Array.Empty<string>();

        internal ReplayFilter Filter { get; set; }
        internal string? Tag { get; set; }
        internal ReplaySortKey SortKey { get; set; } = ReplaySortKey.Date;
        internal bool Descending { get; set; } = true;

        internal string Search
        {
            get => search;
            set
            {
                search = value;
                terms = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            }
        }

        internal void Apply(IReadOnlyList<ReplayEntry> entries, List<ReplayEntry> results)
        {
            results.Clear();
            for (int i = 0; i < entries.Count; i++)
                if (Includes(entries[i])) results.Add(entries[i]);
            results.Sort(this);
        }

        int IComparer<ReplayEntry>.Compare(ReplayEntry x, ReplayEntry y)
        {
            int order = CompareByKey(x, y);
            if (order != 0) return Descending ? -order : order;
            order = StringComparer.OrdinalIgnoreCase.Compare(x.Name, y.Name);
            return order != 0 ? order : string.CompareOrdinal(x.Name, y.Name);
        }

        private int CompareByKey(ReplayEntry x, ReplayEntry y) => SortKey switch
        {
            ReplaySortKey.Duration => x.Info.Facts.Duration.CompareTo(y.Info.Facts.Duration),
            ReplaySortKey.Size => x.Size.CompareTo(y.Size),
            ReplaySortKey.Name => StringComparer.OrdinalIgnoreCase.Compare(x.Name, y.Name),
            ReplaySortKey.Opened => x.Info.Notes.LastOpenedTicks.CompareTo(y.Info.Notes.LastOpenedTicks),
            _ => x.Date.CompareTo(y.Date)
        };

        private bool Includes(ReplayEntry entry)
        {
            if (!PassesFilter(entry)) return false;
            if (!string.IsNullOrEmpty(Tag) && !entry.Info.Notes.HasTag(Tag!)) return false;
            foreach (string term in terms)
                if (!Mentions(entry, term)) return false;
            return true;
        }

        private bool PassesFilter(ReplayEntry entry) =>
            (!Wants(ReplayFilter.Favourites) || entry.Info.Notes.Favourite)
            && (!Wants(ReplayFilter.WithVoice) || entry.Info.Facts.HasVoice)
            && (!Wants(ReplayFilter.WithCameraPath) || entry.HasCameraPath)
            && (!Wants(ReplayFilter.WithHighlights) || entry.Info.Facts.HighlightCount > 0);

        private bool Wants(ReplayFilter flag) => (Filter & flag) != 0;

        private static bool Mentions(ReplayEntry entry, string term) =>
            Contains(entry.Name, term)
            || Contains(entry.Info.Notes.Description, term)
            || Contains(entry.Info.Facts.Map, term)
            || AnyContains(entry.Info.Notes.Tags, term)
            || AnyContains(entry.Info.Facts.PlayerNames, term);

        private static bool AnyContains(IReadOnlyList<string> texts, string term)
        {
            for (int i = 0; i < texts.Count; i++)
                if (Contains(texts[i], term)) return true;
            return false;
        }

        private static bool Contains(string text, string term) => text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
