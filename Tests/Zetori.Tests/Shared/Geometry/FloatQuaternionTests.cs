// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Shared.Geometry
{
    public sealed class FloatQuaternionTests
    {
        private const int Precision = 3;

        [Theory]
        [InlineData(0f, 90f, 0f, 1f, 0f, 0f)]
        [InlineData(0f, -90f, 0f, -1f, 0f, 0f)]
        [InlineData(90f, 0f, 0f, 0f, -1f, 0f)]
        public void EulerAnglesTurnForwardTheWayTheGameDoes(float pitch, float yaw, float roll, float x, float y, float z)
        {
            Float3 forward = FloatQuaternion.FromEuler(pitch, yaw, roll).Forward;
            Assert.Equal(x, forward.X, Precision);
            Assert.Equal(y, forward.Y, Precision);
            Assert.Equal(z, forward.Z, Precision);
        }

        [Theory]
        [InlineData(10f, 20f, 30f)]
        [InlineData(-45f, 170f, -100f)]
        [InlineData(89f, -3f, 1f)]
        public void EulerAnglesRoundTrip(float pitch, float yaw, float roll)
        {
            Float3 euler = FloatQuaternion.FromEuler(pitch, yaw, roll).ToEuler();
            Assert.Equal(pitch, euler.X, 1);
            Assert.Equal(yaw, euler.Y, 1);
            Assert.Equal(roll, euler.Z, 1);
        }

        [Fact]
        public void StraightUpKeepsAFiniteYaw()
        {
            Float3 euler = FloatQuaternion.FromEuler(-90f, 40f, 0f).ToEuler();
            Assert.Equal(-90f, euler.X, 1);
            Assert.Equal(40f, euler.Y, 1);
            Assert.Equal(0f, euler.Z, 1);
        }

        [Fact]
        public void LookingAlongADirectionMatchesTheSameEulerAngles()
        {
            FloatQuaternion expected = FloatQuaternion.FromEuler(20f, 65f, 0f);
            FloatQuaternion look = FloatQuaternion.LookRotation(expected.Forward, Float3.Up);
            Assert.True(FloatQuaternion.AngleBetween(expected, look) < 0.1f);
        }

        [Fact]
        public void LookingStraightDownStillGivesAUsableRotation()
        {
            Float3 forward = FloatQuaternion.LookRotation(new Float3(0f, -1f, 0f), Float3.Up).Forward;
            Assert.Equal(-1f, forward.Y, Precision);
        }

        [Fact]
        public void SlerpTakesTheShortWayRound()
        {
            FloatQuaternion from = FloatQuaternion.FromEuler(0f, 170f, 0f);
            FloatQuaternion to = FloatQuaternion.FromEuler(0f, -170f, 0f);
            Float3 halfway = FloatQuaternion.Slerp(from, to, 0.5f).Forward;
            Assert.Equal(-1f, halfway.Z, Precision);
        }

        [Fact]
        public void SlerpIgnoresWhichSignARotationIsStoredWith()
        {
            FloatQuaternion from = FloatQuaternion.FromEuler(0f, 10f, 0f);
            FloatQuaternion to = FloatQuaternion.FromEuler(0f, 50f, 0f);
            Assert.True(FloatQuaternion.AngleBetween(FloatQuaternion.Slerp(from, to, 0.25f), FloatQuaternion.Slerp(from, to.Negated, 0.25f)) < 0.05f);
        }

        [Fact]
        public void AZeroQuaternionNormalizesToIdentity() =>
            Assert.Equal(FloatQuaternion.Identity, new FloatQuaternion(0f, 0f, 0f, 0f).Normalized);
    }
}
