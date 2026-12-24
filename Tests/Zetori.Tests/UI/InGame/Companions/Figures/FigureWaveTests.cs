// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.InGame.Companions.Figures;

namespace Zetori.Tests.UI.InGame.Companions.Figures
{
    public sealed class FigureWaveTests
    {
        [Fact]
        public void StaysStillUntilItGreets()
        {
            var wave = new FigureWave();
            Assert.False(wave.Waving);
            Assert.Equal(0f, wave.ShoulderWeight);
            Assert.Equal(0f, wave.ArmSwing);
        }

        [Fact]
        public void RaisesHoldsAndLowersTheArm()
        {
            var wave = new FigureWave();
            wave.Start();
            Assert.Equal(0f, wave.ShoulderWeight);
            wave.Step(FigureWave.Seconds * 0.5f);
            Assert.Equal(1f, wave.ShoulderWeight, 3);
            Assert.Equal(1f, wave.HandWeight, 3);
            wave.Step(FigureWave.Seconds);
            Assert.False(wave.Waving);
            Assert.Equal(0f, wave.ShoulderWeight);
        }

        [Fact]
        public void TheShoulderLeadsAndTheHandFollows()
        {
            var wave = new FigureWave();
            wave.Start();
            wave.Step(0.25f);
            Assert.True(wave.ShoulderWeight > wave.ElbowWeight);
            Assert.True(wave.ElbowWeight > wave.HandWeight);
        }

        [Fact]
        public void EveryJointComesToRestTogether()
        {
            var wave = new FigureWave();
            wave.Start();
            wave.Step(FigureWave.Seconds - 0.0001f);
            Assert.InRange(wave.ShoulderWeight, 0f, 0.001f);
            Assert.InRange(wave.ElbowWeight, 0f, 0.001f);
            Assert.InRange(wave.HandWeight, 0f, 0.001f);
        }
    }
}
