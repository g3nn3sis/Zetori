// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Search
{
    internal sealed class SearchEntry<T>
    {
        internal SearchEntry(T owner, string title, string label, string[] foldPath, string? description = null)
        {
            Owner = owner;
            Title = title;
            Label = label;
            FoldPath = foldPath;
            Help = description ?? "";
            IsTitle = description != null;
        }

        internal T Owner { get; }

        internal string Title { get; }

        internal string Label { get; }

        internal bool IsTitle { get; }

        internal string Help { get; set; }

        internal IReadOnlyList<string> FoldPath { get; }
    }
}
