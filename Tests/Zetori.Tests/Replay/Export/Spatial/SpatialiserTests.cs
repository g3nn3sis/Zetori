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

        [Theory]
        [InlineData(0.9f, 30f, 0.6235f, 1.2597f)]
        [InlineData(0.9f, 60f, 0.2602f, 1.3618f)]
        [InlineData(0.9f, 90f, 0.0999f, 1.3712f)]
        [InlineData(0.9f, 150f, 0.6233f, 1.2593f)]
        [InlineData(1f, 45f, 0.3659f, 1.3656f)]
        public void SoundsArePannedAsUnityPansThemDuringPlayback(float spatialBlend, float azimuth, float left, float right)
        {
            double angle = azimuth * Math.PI / 180.0;
            AudioFalloff falloff = AudioFalloff.Sampled(spatialBlend, new[] { 0f }, new[] { 1f });

            (float Left, float Right) heard = Heard((float)Math.Sin(angle) * 5f, (float)Math.Cos(angle) * 5f, falloff);

            Assert.InRange(heard.Left, left - 0.003f, left + 0.003f);
            Assert.InRange(heard.Right, right - 0.003f, right + 0.003f);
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
            (float near, _) = Heard(0f, 2f, AudioFalloff.Inverse(1f, 1f));
            (float far, _) = Heard(0f, 8f, AudioFalloff.Inverse(1f, 1f));

            Assert.Equal(0.5f, near, 4);
            Assert.Equal(0.125f, far, 4);
        }
    }
}
