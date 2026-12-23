// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Sky;

namespace Zetori.Tests.Sky
{
    public sealed class SkyMomentsTests
    {
        [Theory]
        [InlineData(0, (int)SkyMoment.Night)]
        [InlineData(1, (int)SkyMoment.Morning)]
        [InlineData(3, (int)SkyMoment.Day)]
        [InlineData(6, (int)SkyMoment.Day)]
        [InlineData(7, (int)SkyMoment.Evening)]
        [InlineData(9, (int)SkyMoment.Night)]
        public void TimeSlotsMapToMoments(int slot, int moment) => Assert.Equal((SkyMoment)moment, SkyMoments.At(slot));
    }
}
