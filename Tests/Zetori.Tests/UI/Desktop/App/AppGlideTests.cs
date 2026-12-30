// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.App;

namespace Zetori.Tests.UI.Desktop.App
{
    public sealed class AppGlideTests
    {
        private const float Frame = 1f / 60f;
        private static readonly AppFrame Small = new AppFrame(100, 100, 900, 500), Large = new AppFrame(10, 10, 1900, 1060);
        private readonly AppGlide glide = new AppGlide();

        [Fact]
        public void TheFirstPlaceIsUsedAtOnce() => Assert.True(glide.Step(Small, Frame, false).Matches(Small));

        [Fact]
        public void ANewPlaceIsReachedSmoothly()
        {
            glide.Step(Small, Frame, false);
            AppFrame between = glide.Step(Large, 0.1f, false);
            Assert.InRange(between.Width, Small.Width + 1, Large.Width - 1);
            for (int i = 0; i < 60; i++) between = glide.Step(Large, Frame, false);
            Assert.True(between.Matches(Large));
        }

        [Fact]
        public void DraggingFollowsTheMouseAtOnce()
        {
            glide.Step(Small, Frame, false);
            Assert.True(glide.Step(Large, Frame, true).Matches(Large));
        }

        [Fact]
        public void AnotherScaleKeepsTheMiddleWhereItWas()
        {
            AppFrame scaled = Small.Rescaled(0.5f);
            Assert.Equal((550f * 0.5f, 350f * 0.5f), (scaled.X + scaled.Width / 2, scaled.Y + scaled.Height / 2));
            Assert.Equal((900f, 500f), (scaled.Width, scaled.Height));
        }
    }
}
