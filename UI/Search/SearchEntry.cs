// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Search
{
    internal sealed class SearchEntry<T>
    {
        internal SearchEntry(T panel, string title, string label, string[] foldPath, string? description = null)
        {
            Panel = panel;
            Title = title;
            Label = label;
            FoldPath = foldPath;
            Help = description ?? "";
            IsPanel = description != null;
        }

        internal T Panel { get; }

        internal string Title { get; }

        internal string Label { get; }

        internal bool IsPanel { get; }

        internal string Help { get; set; }

        internal IReadOnlyList<string> FoldPath { get; }

        internal string Shown => IsPanel ? Label + " panel" : Label + " (" + Title + ")";
    }
}
