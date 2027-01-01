// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppForm
    {
        internal AppForm(DesktopMenu menu, DesktopSurface surface, string key, Action<IControlSurface> content, AppView? view, SectionId? source, FormFolds folds)
        {
            Surface = surface;
            State = new WindowState(key + "-");
            Content = content;
            View = view;
            Source = source;
            Folds = folds;
            Draw = surface.Attach(menu, State, content);
        }

        internal DesktopSurface Surface { get; }

        internal WindowState State { get; }

        internal Action<IControlSurface> Content { get; }

        internal AppView? View { get; }

        internal SectionId? Source { get; }

        internal FormFolds Folds { get; }

        internal Action<IControlSurface> Draw { get; }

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
