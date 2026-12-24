// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsBackoffTests
    {
        [Fact]
        public void GrowsToACapAndRestartsAfterSuccess()
        {
            var backoff = new ObsBackoff();

            Assert.Equal(new[] { 1, 2, 4, 8, 15, 30, 30, 30 },
                Enumerable.Range(0, 8).Select(_ => (int)backoff.Next().TotalSeconds));

            backoff.Reset();
            Assert.Equal(TimeSpan.FromSeconds(1), backoff.Next());
        }
    }
}
