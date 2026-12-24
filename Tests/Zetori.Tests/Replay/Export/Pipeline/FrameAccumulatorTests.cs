// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export.Pipeline;

namespace Zetori.Tests.Replay.Export.Pipeline
{
    public sealed class FrameAccumulatorTests
    {
        [Fact]
        public void AveragesTheFramesItIsGiven()
        {
            var accumulator = new FrameAccumulator();
            accumulator.Add(new byte[] { 0, 10, 255, 255 });
            accumulator.Add(new byte[] { 100, 11, 255, 0 });
            var result = new byte[4];

            accumulator.Resolve(result);

            Assert.Equal(new byte[] { 50, 11, 255, 128 }, result);
        }

        [Fact]
        public void StartsAfreshAfterResolving()
        {
            var accumulator = new FrameAccumulator();
            var result = new byte[2];
            accumulator.Add(new byte[] { 200, 200 });
            accumulator.Resolve(result);
            accumulator.Add(new byte[] { 4, 8 });

            accumulator.Resolve(result);

            Assert.Equal(new byte[] { 4, 8 }, result);
        }
    }
}
