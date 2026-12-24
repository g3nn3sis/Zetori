// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal sealed class LibraryView
    {
        private readonly ReplayQuery query = new ReplayQuery();
        private readonly List<ReplayEntry> results = new List<ReplayEntry>();
        private int seenVersion = -1;
        private int page;
        private bool stale = true;

        internal LibrarySelection Selection { get; } = new LibrarySelection();
        internal IReadOnlyList<ReplayEntry> Results => results;
        internal int Revision { get; private set; }

        internal string Search
        {
            get => query.Search;
            set
            {
                if (value == query.Search) return;
                query.Search = value;
                Restart();
            }
        }

        internal ReplayFilter Filter
        {
            get => query.Filter;
            set
            {
                if (value == query.Filter) return;
                query.Filter = value;
                Restart();
            }
        }

        internal string? Tag
        {
            get => query.Tag;
            set
            {
                if (value == query.Tag) return;
                query.Tag = value;
                Restart();
            }
        }

        internal void Sort(ReplaySortKey key, bool descending)
        {
            if (key == query.SortKey && descending == query.Descending) return;
            query.SortKey = key;
            query.Descending = descending;
            Restart();
        }

        internal bool Refresh(IReadOnlyList<ReplayEntry> entries, int version)
        {
            if (!stale && version == seenVersion) return false;
            if (version != seenVersion) Prune(entries);
            seenVersion = version;
            stale = false;
            query.Apply(entries, results);
            Revision++;
            return true;
        }

        internal ReplayPage Page(int size)
        {
            var current = new ReplayPage(page, size, results.Count);
            page = current.Index;
            return current;
        }

        internal void Turn(int pages) => page += pages;

        private void Prune(IReadOnlyList<ReplayEntry> entries)
        {
            Selection.Prune(entries);
            if (query.Tag is string tag && !entries.Any(entry => entry.Info.Notes.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase)))
                Tag = null;
        }

        private void Restart()
        {
            stale = true;
            page = 0;
        }
    }
}
