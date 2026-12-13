// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Rules.Rounds;

namespace Zetori.Tests.AutoRef.Rules.Rounds
{
    public sealed class RoundJudgeTests
    {
        [Fact]
        public void TwoSecondsApartIsReplay()
        {
            Assert.Equal(RoundOutcome.Replay, RoundJudge.Judge(95f, 97f));
        }

        [Fact]
        public void JustOverTwoSecondsIsWin()
        {
            Assert.Equal(RoundOutcome.BWins, RoundJudge.Judge(95f, 97.01f));
        }

        [Fact]
        public void BothTimecappedIsReplay()
        {
            Assert.Equal(RoundOutcome.Replay, RoundJudge.Judge(180f, 180f));
        }

        [Fact]
        public void LongerTimeWins()
        {
            Assert.Equal(RoundOutcome.AWins, RoundJudge.Judge(60f, 30f));
        }

        [Fact]
        public void TwoSecondsApartWithFloatErrorIsReplay()
        {
            Assert.Equal(RoundOutcome.Replay, RoundJudge.Judge(9.1f, 7.1f));
        }
    }
}
