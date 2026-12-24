// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using Xunit;

namespace Zetori.Tests.Obs
{
    internal static class Wait
    {
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

        internal static async Task Until(Func<bool> condition)
        {
            var elapsed = Stopwatch.StartNew();
            while (!condition())
            {
                Assert.True(elapsed.Elapsed < Limit, "The expected state was not reached.");
                await Task.Delay(1);
            }
        }
    }
}
