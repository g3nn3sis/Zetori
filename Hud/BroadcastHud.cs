// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Hud
{
    internal static class BroadcastHud
    {
        internal static bool Hidden { get; private set; }

        internal static void Toggle() => Hidden = !Hidden;

        internal static bool Shows(bool broadcast, bool editing) => !broadcast || editing || !Hidden;
    }
}
