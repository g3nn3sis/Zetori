// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppFind
    {
        internal AppFind(string title, string about, string where, IconGraphic? icon, Action run) =>
            (Title, About, Where, Icon, Run) = (title, about, where, icon, run);

        internal string Title { get; }

        internal string About { get; }

        internal string Where { get; }

        internal IconGraphic? Icon { get; }

        internal Action Run { get; }
    }
}
