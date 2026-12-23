// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Functions
{
    [Flags]
    internal enum FunctionReach
    {
        Desktop = 1,
        Headset = 2,
        Both = Desktop | Headset
    }
}
