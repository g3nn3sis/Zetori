// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared
{
    internal static class GameTypes
    {
        internal static Type? Find(string name) => typeof(VRRig).Assembly.GetType(name);
    }
}
