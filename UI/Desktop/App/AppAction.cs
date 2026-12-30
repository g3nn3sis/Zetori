// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App
{
    internal readonly struct AppAction
    {
        internal readonly string Caption;
        internal readonly Action Run;
        internal readonly bool Primary, Enabled;

        internal AppAction(string caption, Action run, bool primary = false, bool enabled = true) =>
            (Caption, Run, Primary, Enabled) = (caption, run, primary, enabled);
    }
}
