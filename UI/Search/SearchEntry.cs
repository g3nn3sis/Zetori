// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Search
{
    internal sealed class SearchEntry
    {
        internal PanelId Panel { get; }
        internal string Label { get; }
        internal string Help { get; set; }
        internal string Fold { get; }
        internal bool IsPanel { get; }

        internal SearchEntry(PanelId panel, string label, string help, string fold, bool isPanel)
        {
            Panel = panel;
            Label = label;
            Help = help;
            Fold = fold;
            IsPanel = isPanel;
        }

        internal string Shown => IsPanel ? $"{Label} panel" : $"{Label} ({PanelCatalog.Title(Panel)})";
    }
}
