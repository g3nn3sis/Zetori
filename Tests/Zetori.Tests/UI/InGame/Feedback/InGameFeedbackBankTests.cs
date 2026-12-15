// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.InGame.Feedback;

namespace Zetori.Tests.UI.InGame.Feedback
{
    public sealed class InGameFeedbackBankTests
    {
        private const float Frame = 1f / 60f;

        [Fact]
        public void SameIndexAndKindReturnsTheSameFeedback()
        {
            var bank = new InGameFeedbackBank();
            Assert.Same(bank.For(3, 1), bank.For(3, 1));
        }

        [Fact]
        public void DifferentIndexesGetIndependentFeedback()
        {
            var bank = new InGameFeedbackBank();
            bank.For(0, 1).Step(Frame, 1f, false, false);
            Assert.Equal(0f, bank.For(1, 1).Hover);
        }

        [Fact]
        public void ChangingTheKindAtAnIndexStartsFresh()
        {
            var bank = new InGameFeedbackBank();
            for (int i = 0; i < 60; i++) bank.For(2, 1).Step(Frame, 1f, false, false);
            Assert.True(bank.For(2, 1).Hover > 0.5f);
            Assert.Equal(0f, bank.For(2, 4).Hover);
        }

        [Fact]
        public void ResetClearsEverySlot()
        {
            var bank = new InGameFeedbackBank();
            for (int i = 0; i < 60; i++) bank.For(5, 1).Step(Frame, 1f, false, false);
            bank.Reset();
            Assert.Equal(0f, bank.For(5, 1).Hover);
        }
    }
}
