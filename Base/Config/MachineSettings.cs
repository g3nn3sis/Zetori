// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base.Config
{
    internal static class MachineSettings
    {
        internal static bool Holds(string section) => section is "OBS" or "Export" or "Mode";
    }
}
