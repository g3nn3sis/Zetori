// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class PanelOptions
    {
        private readonly PanelRegistration entry;

        internal PanelOptions(PanelRegistration registration) => entry = registration;

        internal string Title => entry.Panel.Title;

        internal string? Badge { get; set; }

        internal bool CanClose { get; set; } = true;

        internal bool Listed { get; set; } = true;

        internal float HeightCap { get; set; } = float.PositiveInfinity;

        internal string? TabHost => entry.TabParent;
    }
}
