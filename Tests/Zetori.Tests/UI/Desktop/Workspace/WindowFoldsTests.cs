// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.Tests.UI.Desktop.Workspace
{
    public sealed class WindowFoldsTests
    {
        [Fact]
        public void NewFoldIsClosed()
        {
            Assert.False(new WindowFolds().IsOpen("Name"));
        }

        [Fact]
        public void FlipOpensThenCloses()
        {
            var folds = new WindowFolds();
            folds.Flip("Name");
            Assert.True(folds.IsOpen("Name"));
            folds.Flip("Name");
            Assert.False(folds.IsOpen("Name"));
        }

        [Fact]
        public void FoldsAreIndependent()
        {
            var folds = new WindowFolds();
            folds.Flip("Name");
            Assert.False(folds.IsOpen("Logos"));
        }

        [Fact]
        public void OpenedFoldSlidesInOverTime()
        {
            var folds = new WindowFolds();
            folds.Flip("Name");
            Assert.True(folds.IsShown("Name"));
            Assert.Equal(0f, folds.Revealed("Name"));
            folds.Advance(WindowFolds.SlideSeconds * 0.5f);
            Assert.Equal(0.5f, folds.Revealed("Name"), 3);
            folds.Advance(WindowFolds.SlideSeconds);
            Assert.Equal(1f, folds.Revealed("Name"));
        }

        [Fact]
        public void ClosedFoldStaysShownUntilItHasSlidShut()
        {
            var folds = new WindowFolds();
            folds.Flip("Name");
            folds.Advance(WindowFolds.SlideSeconds);
            folds.Flip("Name");
            folds.Advance(WindowFolds.SlideSeconds * 0.5f);
            Assert.True(folds.IsShown("Name"));
            folds.Advance(WindowFolds.SlideSeconds);
            Assert.False(folds.IsShown("Name"));
            Assert.Equal(0f, folds.Revealed("Name"));
        }

        [Fact]
        public void OpenIsIdempotent()
        {
            var folds = new WindowFolds();
            folds.Open("Name");
            folds.Open("Name");
            Assert.True(folds.IsOpen("Name"));
            folds.Flip("Name");
            Assert.False(folds.IsOpen("Name"));
        }
    }
}
