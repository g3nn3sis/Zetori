// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.InGame.Feedback;

namespace Zetori.Tests.UI.InGame.Feedback
{
    public sealed class InGameElementFeedbackTests
    {
        private const float Frame = 1f / 60f;

        [Fact]
        public void HoverEasesTowardTheTargetInsteadOfSnapping()
        {
            var feedback = new InGameElementFeedback();
            feedback.Step(Frame, 1f, false, false);
            Assert.InRange(feedback.Hover, 0.05f, 0.95f);
            for (int i = 0; i < 120; i++) feedback.Step(Frame, 1f, false, false);
            Assert.Equal(1f, feedback.Hover, 0.01f);
        }

        [Fact]
        public void HoverReleasesBackToZero()
        {
            var feedback = new InGameElementFeedback();
            for (int i = 0; i < 120; i++) feedback.Step(Frame, 1f, false, false);
            for (int i = 0; i < 240; i++) feedback.Step(Frame, 0f, false, false);
            Assert.Equal(0f, feedback.Hover, 0.01f);
        }

        [Fact]
        public void PressRisesWhilePressedAndReboundsPastZeroOnRelease()
        {
            var feedback = new InGameElementFeedback();
            for (int i = 0; i < 30; i++) feedback.Step(Frame, 1f, true, false);
            Assert.Equal(1f, feedback.Press, 0.05f);
            float lowest = 0f;
            for (int i = 0; i < 60; i++)
            {
                feedback.Step(Frame, 1f, false, false);
                lowest = Math.Min(lowest, feedback.Press);
            }
            Assert.True(lowest < -0.005f);
        }

        [Fact]
        public void PressMixNeverLeavesTheUnitRange()
        {
            var feedback = new InGameElementFeedback();
            for (int i = 0; i < 40; i++)
            {
                feedback.Step(Frame, 1f, i % 10 < 5, false);
                Assert.InRange(feedback.PressMix, 0f, 1f);
            }
        }

        [Fact]
        public void FirstSightOfAnActiveElementStartsFullyActive()
        {
            var feedback = new InGameElementFeedback();
            feedback.Step(Frame, 0f, false, true);
            Assert.Equal(1f, feedback.Active, 0.0001f);
        }

        [Fact]
        public void TurningActiveCrossfadesAndBumpsTheElement()
        {
            var feedback = new InGameElementFeedback();
            feedback.Step(Frame, 0f, false, false);
            feedback.Step(Frame, 0f, false, true);
            Assert.InRange(feedback.Active, 0.05f, 0.95f);
            float lowest = 0f;
            for (int i = 0; i < 40; i++)
            {
                feedback.Step(Frame, 0f, false, true);
                lowest = Math.Min(lowest, feedback.Press);
            }
            Assert.True(lowest < -0.005f);
        }

        [Fact]
        public void ResetReturnsToTheUntouchedState()
        {
            var feedback = new InGameElementFeedback();
            for (int i = 0; i < 30; i++) feedback.Step(Frame, 1f, true, true);
            feedback.Reset();
            Assert.Equal(0f, feedback.Hover);
            Assert.Equal(0f, feedback.Active);
            Assert.Equal(0f, feedback.Press);
        }
    }
}
