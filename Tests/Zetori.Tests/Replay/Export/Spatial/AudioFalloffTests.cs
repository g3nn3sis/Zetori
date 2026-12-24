// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export.Spatial;

namespace Zetori.Tests.Replay.Export.Spatial
{
    public sealed class AudioFalloffTests
    {
        [Theory]
        [InlineData(0f, 1f)]
        [InlineData(1f, 1f)]
        [InlineData(4f, 0.25f)]
        [InlineData(10f, 0.1f)]
        [InlineData(40f, 0.1f)]
        public void InverseFallsOffBeyondTheNearDistanceAndStopsAtTheFarOne(float distance, float gain) =>
            Assert.Equal(gain, AudioFalloff.Inverse(1f, 1f, 10f).Gain(distance), 4);

        [Theory]
        [InlineData(1f, 1f)]
        [InlineData(6f, 0.5f)]
        [InlineData(11f, 0f)]
        [InlineData(30f, 0f)]
        public void LinearReachesSilenceAtTheFarDistance(float distance, float gain) =>
            Assert.Equal(gain, AudioFalloff.Linear(1f, 1f, 11f).Gain(distance), 4);

        [Fact]
        public void SampledCurvesAreInterpolatedAndHeldAtTheEnds()
        {
            AudioFalloff falloff = AudioFalloff.Sampled(1f, new[] { 0f, 10f }, new[] { 1f, 0.2f });

            Assert.Equal(1f, falloff.Gain(-1f), 4);
            Assert.Equal(0.6f, falloff.Gain(5f), 4);
            Assert.Equal(0.2f, falloff.Gain(50f), 4);
        }

        [Fact]
        public void TheFlatPartOfTheSoundIgnoresDistance() =>
            Assert.Equal(0.325f, AudioFalloff.Inverse(0.9f, 1f, 100f).Gain(4f), 4);

        [Theory]
        [InlineData(0f, 1f)]
        [InlineData(5f, 0.829f)]
        [InlineData(10f, 0.6553f)]
        [InlineData(20f, 0.367f)]
        [InlineData(100f, 0.146f)]
        public void VoicesFollowTheGamesOwnCurve(float distance, float gain) =>
            Assert.Equal(gain, AudioFalloff.Voice.Gain(distance), 2);
    }
}
