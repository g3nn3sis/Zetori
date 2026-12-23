// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base.Config.Keys
{
    internal static class KeyScopes
    {
        internal static bool ActiveTogether(KeyScope first, KeyScope second) => (first, second) switch
        {
            (KeyScope.SpectatorCamera, KeyScope.WebCamera) => false,
            (KeyScope.WebCamera, KeyScope.SpectatorCamera) => false,
            (KeyScope.Recording, KeyScope.Replay) => false,
            (KeyScope.Replay, KeyScope.Recording) => false,
            _ => true
        };
    }
}
