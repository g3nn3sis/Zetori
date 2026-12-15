// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Search
{
    internal sealed class SearchEntry<T>
    {
        public T Panel { get; }
        public string Label { get; }
        public string Help { get; internal set; }
        public string Fold { get; }
        public bool IsPanel { get; }

        internal SearchEntry(T panel, string title, string label, string help, string fold, bool isPanel)
        {
            Panel = panel;
            Title = title;
            Label = label;
            Help = help;
            Fold = fold;
            IsPanel = isPanel;
        }

        public string Title { get; }

        public string Shown => IsPanel ? $"{Label} panel" : $"{Label} ({Title})";
    }
}
