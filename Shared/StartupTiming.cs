// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using Zetori.Base;

namespace Zetori.Shared
{
    internal static class StartupTiming
    {
        private const long ReportMilliseconds = 30;

        internal static Stopwatch Begin() => Stopwatch.StartNew();

        internal static void Report(string work, Stopwatch watch)
        {
            if (watch.ElapsedMilliseconds >= ReportMilliseconds) Log.Info($"Startup timing: {work} took {watch.ElapsedMilliseconds} ms.");
        }
    }
}
