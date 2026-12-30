// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Desktop.Workspace;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppForm
    {
        internal AppForm(DesktopMenu menu, Panel panel, string key, Action<IPanelSurface> content, FormFolds folds = FormFolds.Open)
        {
            Panel = panel;
            State = new PanelState(key + "-");
            Folds = folds;
            Draw = panel.Attach(menu, State, key, content);
        }

        internal Panel Panel { get; }

        internal PanelState State { get; }

        internal FormFolds Folds { get; }

        internal Action<IPanelSurface> Draw { get; }

        internal int DrawnAt { get; set; } = -1;
    }
}
