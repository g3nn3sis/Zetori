// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.Tests.UI.Desktop.Workspace
{
    public sealed class WindowMetricsTests
    {
        [Theory]
        [InlineData(142, 0, 4)]
        [InlineData(142, 0.5f, 71)]
        [InlineData(142, 1, 138)]
        [InlineData(4, 2, 2)]
        public void HandlesStayOnTheTrack(float width, float amount, float center)
        {
            Assert.Equal(center, WindowMetrics.HandlePosition(width, amount));
        }

        [Theory]
        [InlineData(142, 24, 24)]
        [InlineData(100, 86, 54)]
        [InlineData(8, 40, 0)]
        public void LongValuesLeaveRoomForTheSliderLabel(float available, float measured, float expected)
        {
            Assert.Equal(expected, WindowMetrics.ValueWidth(available, measured), 3);
        }

        [Theory]
        [InlineData(11)]
        [InlineData(14)]
        [InlineData(32)]
        public void LargerTextNeverShrinksTheRows(int fontSize)
        {
            Assert.True(WindowMetrics.Line(fontSize, false) >= WindowMetrics.Line(11, false));
            Assert.True(WindowMetrics.Line(fontSize, true) >= WindowMetrics.Line(11, true));
            Assert.True(WindowMetrics.Header(fontSize) >= WindowMetrics.Header(11));
            Assert.True(WindowMetrics.Line(fontSize, false) > fontSize);
        }

        [Theory]
        [InlineData(2, false, 2)]
        [InlineData(2, true, 1)]
        [InlineData(0, true, 0)]
        [InlineData(16, false, 16)]
        public void CompactTakesOneUnitOffTheGap(int spacing, bool compact, float expected)
        {
            Assert.Equal(expected, WindowMetrics.Gap(spacing, compact));
        }
    }
}
