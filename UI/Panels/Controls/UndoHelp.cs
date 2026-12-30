// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;

namespace Zetori.UI.Panels.Controls
{
    internal static class UndoHelp
    {
        internal static string Where => CasterConfig.App.Active ? "Undo in Settings" : "Undo in Interface";
    }
}
