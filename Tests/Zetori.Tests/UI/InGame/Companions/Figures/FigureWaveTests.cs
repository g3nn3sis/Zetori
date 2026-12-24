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
            Assert.Equal(0f, wave.Weight);
        }

        [Fact]
        public void RaisesHoldsAndLowersTheArm()
        {
            var wave = new FigureWave();
            wave.Start();
            Assert.Equal(0f, wave.Weight);
            wave.Step(FigureWave.Seconds * 0.5f);
            Assert.Equal(1f, wave.Weight, 3);
            wave.Step(FigureWave.Seconds);
            Assert.False(wave.Waving);
            Assert.Equal(0f, wave.Weight);
        }
    }
}
