// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class ExportRangesTests
    {
        private static readonly RenderRange[] Highlights = { new RenderRange(2.0, 7.0), new RenderRange(20.0, 40.0) };

        private static IReadOnlyList<RenderRange> For(object mode) =>
            ExportRanges.For((ExportRangeMode)mode, 30.0, new RenderRange(4.0, 9.0), Highlights, new RenderRange(-1.0, 99.0));

        [Fact]
        public void TakesTheWholeReplay() => Assert.Equal(new[] { new RenderRange(0.0, 30.0) }, For(ExportRangeMode.WholeReplay));

        [Fact]
        public void TakesTheMarkedRange() => Assert.Equal(new[] { new RenderRange(4.0, 9.0) }, For(ExportRangeMode.Marked));

        [Fact]
        public void TakesEveryHighlightInsideTheReplay() =>
            Assert.Equal(new[] { new RenderRange(2.0, 7.0), new RenderRange(20.0, 30.0) }, For(ExportRangeMode.Highlights));

        [Fact]
        public void KeepsACustomRangeInsideTheReplay() => Assert.Equal(new[] { new RenderRange(0.0, 30.0) }, For(ExportRangeMode.Custom));
    }
}
