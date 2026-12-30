// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Desktop.Workspace;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppForm
    {
        internal AppForm(DesktopMenu menu, Panel panel, string key, Action<IPanelSurface> content, AppView? view, PanelId? source, FormFolds folds)
        {
            Panel = panel;
            State = new PanelState(key + "-");
            Content = content;
            View = view;
            Source = source;
            Folds = folds;
            Draw = panel.Attach(menu, State, key, content);
        }

        internal Panel Panel { get; }

        internal PanelState State { get; }

        internal Action<IPanelSurface> Content { get; }

        internal AppView? View { get; }

        internal PanelId? Source { get; }

        internal FormFolds Folds { get; }

        internal Action<IPanelSurface> Draw { get; }

        internal int DrawnAt { get; set; } = -1;

        internal void Seek(IReadOnlyList<string> folds, string? row)
        {
            foreach (string fold in folds)
            {
                State.Folds.Open(fold);
                State.Sought = fold;
            }
            State.SoughtFor = 0;
            State.SoughtRow = row != null && (folds.Count == 0 || folds[folds.Count - 1] != row || Folds == FormFolds.Closed) ? row : null;
        }
    }
}
