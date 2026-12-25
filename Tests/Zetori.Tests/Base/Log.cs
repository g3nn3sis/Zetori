// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base
{
    internal static class Log
    {
        internal static void Debug(string message) { }

        internal static void Warning(string message) { }

        internal static void WarningOnce(string key, string message) { }

        internal static void ExceptionOnce(string key, Exception exception, string context) { }
    }
}
