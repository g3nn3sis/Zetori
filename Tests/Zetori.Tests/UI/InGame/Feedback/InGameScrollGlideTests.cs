// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.InGame.Feedback;

namespace Zetori.Tests.UI.InGame.Feedback
{
    public sealed class InGameScrollGlideTests
    {
        private const float Frame = 1f / 60f;

        [Fact]
        public void GlidesTowardTheAimedPositionOverSeveralFrames()
        {
            var glide = new InGameScrollGlide();
            glide.Aim(0.3f);
            glide.Step(Frame, 1f);
            Assert.InRange(glide.Value, 0.001f, 0.299f);
            for (int i = 0; i < 120; i++) glide.Step(Frame, 1f);
            Assert.Equal(0.3f, glide.Value);
        }

        [Fact]
        public void SettingAsideForAConfirmationBringsTheScrollPositionBack()
        {
            var glide = new InGameScrollGlide();
            glide.Snap(0.3f);
            glide.SetAside(true);
            glide.Step(Frame, 0f);
            Assert.Equal(0f, glide.Value);
            glide.SetAside(true);
            glide.SetAside(false);
            glide.Step(Frame, 1f);
            Assert.Equal(0.3f, glide.Value);
        }

        [Fact]
        public void ResettingForgetsThePositionSetAside()
        {
            var glide = new InGameScrollGlide();
            glide.Snap(0.3f);
            glide.SetAside(true);
            glide.Reset();
            glide.SetAside(false);
            glide.Step(Frame, 1f);
            Assert.Equal(0f, glide.Value);
        }

        [Fact]
        public void TargetIsClampedToTheScrollableRange()
        {
            var glide = new InGameScrollGlide();
            glide.Aim(5f);
            glide.Step(Frame, 0.4f);
            Assert.Equal(0.4f, glide.Target);
            glide.Aim(-2f);
            glide.Step(Frame, 0.4f);
            Assert.Equal(0f, glide.Target);
        }

        [Fact]
        public void ShrinkingContentPullsTheValueBackInRange()
        {
            var glide = new InGameScrollGlide();
            glide.Snap(0.5f);
            glide.Step(Frame, 0.2f);
            Assert.True(glide.Value <= 0.2f);
        }

        [Fact]
        public void SnapJumpsValueAndTargetTogether()
        {
            var glide = new InGameScrollGlide();
            glide.Aim(0.8f);
            glide.Snap(0.1f);
            Assert.Equal(0.1f, glide.Value);
            Assert.Equal(0.1f, glide.Target);
        }
    }
}
