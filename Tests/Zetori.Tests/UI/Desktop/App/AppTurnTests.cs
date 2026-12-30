// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.App;

namespace Zetori.Tests.UI.Desktop.App
{
    public sealed class AppTurnTests
    {
        private const float Frame = 1f / 60f;
        private readonly AppTurn turn = new AppTurn();

        [Fact]
        public void TheOldPageLeavesBeforeTheNewOneArrives()
        {
            Assert.False(turn.Turn(3, false));
            Assert.Equal(0, turn.Shown);
            Settle(3);
            Assert.Equal((3, 1f), (turn.Shown, turn.Level));
        }

        [Fact]
        public void ThePageKeepsMovingTheSameWay()
        {
            turn.Turn(3, false);
            turn.Step(Frame, false);
            Assert.True(turn.Drift < 0);
            while (!turn.Turn(3, false)) turn.Step(Frame, false);
            Assert.True(turn.Drift > 0);
        }

        [Fact]
        public void GoingBackBeforeItLeftBringsItBackWithoutAJump()
        {
            turn.Turn(3, false);
            turn.Step(Frame, false);
            bool left = turn.Drift < 0;
            Assert.False(turn.Turn(0, false));
            Assert.Equal(left, turn.Drift < 0);
            Settle(0);
            Assert.Equal((0, 0f), (turn.Shown, turn.Drift));
        }

        [Fact]
        public void WithoutAnimationsItChangesAtOnce()
        {
            Assert.True(turn.Turn(3, true));
            Assert.Equal((3, 1f), (turn.Shown, turn.Level));
        }

        private void Settle(int wanted)
        {
            for (int i = 0; i < 60; i++)
            {
                turn.Turn(wanted, false);
                turn.Step(Frame, false);
            }
        }
    }
}
