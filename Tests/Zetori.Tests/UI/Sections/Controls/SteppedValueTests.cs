// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Sections.Controls;

namespace Zetori.Tests.UI.Sections.Controls
{
    public sealed class SteppedValueTests
    {
        [Theory]
        [InlineData(60f, 1f, 0.01f, 0.6f)]
        [InlineData(85f, 1f, 0.01f, 0.85f)]
        [InlineData(0.6f, 0.05f, 1f, 0.6f)]
        [InlineData(2.39f, 0.01f, 1f, 2.39f)]
        [InlineData(-33.4f, 1f, 0.01f, -0.33f)]
        public void AValueOnTheScaleIsStoredExactly(float shown, float step, float scale, float stored)
        {
            Assert.Equal(stored, SteppedValue.Stored(shown, step, scale));
        }

        [Fact]
        public void EveryPercentageComesBackAsTheNumberItShows()
        {
            for (int percent = -100; percent <= 200; percent++)
                Assert.Equal((float)(percent / 100m), SteppedValue.Stored(percent / 100f / 0.01f, 1f, 0.01f));
        }
    }
}
