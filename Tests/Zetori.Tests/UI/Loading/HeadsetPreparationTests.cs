// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Loading;

namespace Zetori.Tests.UI.Loading
{
    public sealed class HeadsetPreparationTests
    {
        [Fact]
        public void DesktopNeverWaits()
        {
            var preparation = new HeadsetPreparation();
            Assert.True(preparation.Complete(false));
            Assert.False(preparation.Wants(false));
        }

        [Fact]
        public void HeadsetWaitsForBothTabletAndPanel()
        {
            var preparation = new HeadsetPreparation();
            Assert.False(preparation.Complete(true));
            preparation.MarkTabletReady();
            Assert.False(preparation.Complete(true));
            Assert.Equal(0.5f, preparation.Progress);
            preparation.MarkPanelReady();
            Assert.True(preparation.Complete(true));
            Assert.Equal(1f, preparation.Progress);
        }

        [Fact]
        public void HeadsetWaitsOnlyForThePanelWithoutTheCameraTablet()
        {
            var preparation = new HeadsetPreparation();
            preparation.SkipTablet();
            Assert.False(preparation.Complete(true));
            preparation.MarkPanelReady();
            Assert.True(preparation.Complete(true));
        }

        [Fact]
        public void FailureReleasesTheLoadingScreen()
        {
            var preparation = new HeadsetPreparation();
            preparation.Fail();
            Assert.True(preparation.Complete(true));
            Assert.False(preparation.Wants(true));
        }
    }
}
