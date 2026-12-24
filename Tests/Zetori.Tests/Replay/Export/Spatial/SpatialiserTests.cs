// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export.Spatial;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Replay.Export.Spatial
{
    public sealed class SpatialiserTests
    {
        private static readonly Float3 Right = new Float3(1f, 0f, 0f);
        private static readonly AudioFalloff Flat = AudioFalloff.Sampled(1f, new[] { 0f }, new[] { 1f });

        private static (float Left, float Right) Heard(float x, float z, AudioFalloff? falloff = null) =>
            Spatialiser.Place(Float3.Zero, Right, new Float3(x, 0f, z), falloff ?? Flat);

        [Fact]
        public void ASoundOnTheRightIsLouderInTheRightEar()
        {
            (float left, float right) = Heard(3f, 0f);

            Assert.True(right > 1.3f);
            Assert.True(left < 0.2f);
        }

        [Fact]
        public void ASoundOnTheLeftMirrorsOneOnTheRight()
        {
            (float left, float right) = Heard(-3f, 2f);
            (float mirroredLeft, float mirroredRight) = Heard(3f, 2f);

            Assert.Equal(mirroredRight, left, 4);
            Assert.Equal(mirroredLeft, right, 4);
        }

        [Theory]
        [InlineData(0f, 4f)]
        [InlineData(0f, -4f)]
        [InlineData(0f, 0f)]
        public void ASoundStraightAheadBehindOrOnTheListenerIsCentred(float x, float z)
        {
            (float left, float right) = Heard(x, z);

            Assert.Equal(1f, left, 4);
            Assert.Equal(1f, right, 4);
        }

        [Fact]
        public void ASoundAFewCentimetresAwayDoesNotJumpToOneEar()
        {
            (float left, float right) = Heard(0.02f, 0f);

            Assert.True(right - left < 0.15f);
        }

        [Fact]
        public void DistanceQuietensBothEars()
        {
            (float near, _) = Heard(0f, 2f, AudioFalloff.Inverse(1f, 1f, 100f));
            (float far, _) = Heard(0f, 8f, AudioFalloff.Inverse(1f, 1f, 100f));

            Assert.Equal(0.5f, near, 4);
            Assert.Equal(0.125f, far, 4);
        }
    }
}
