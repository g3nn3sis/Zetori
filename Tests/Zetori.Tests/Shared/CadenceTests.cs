// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Shared;

namespace Zetori.Tests.Shared
{
    public sealed class CadenceTests
    {
        private static int CountDue(Cadence cadence, float framesPerSecond, float seconds)
        {
            int due = 0;
            for (int frame = 0; frame < framesPerSecond * seconds; frame++)
                if (cadence.Due(frame / framesPerSecond)) due++;
            return due;
        }

        [Theory]
        [InlineData(72f)]
        [InlineData(90f)]
        [InlineData(144f)]
        public void Holds_its_rate_when_frames_come_faster(float framesPerSecond) =>
            Assert.InRange(CountDue(new Cadence(30f), framesPerSecond, 10f), 299, 301);

        [Fact]
        public void Is_due_every_frame_when_frames_come_slower() =>
            Assert.Equal(200, CountDue(new Cadence(30f), 20f, 10f));

        [Fact]
        public void Is_due_once_after_a_long_gap()
        {
            var cadence = new Cadence(30f);
            cadence.Due(0f);

            Assert.True(cadence.Due(5f));
            Assert.False(cadence.Due(5.011f));
        }

        [Fact]
        public void Is_due_at_once_after_a_reset()
        {
            var cadence = new Cadence(30f);
            cadence.Due(1f);
            cadence.Reset();

            Assert.True(cadence.Due(1.001f));
        }
    }
}
