// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.GameCamera.Cinema;

namespace Zetori.Tests.GameCamera.Cinema
{
    public sealed class PictureRatingTests
    {
        [Fact]
        public void OneColourIsFlat() => Assert.True(PictureRating.IsFlat(Enumerable.Repeat(0.4f, 50).ToArray()));

        [Fact]
        public void ADimSceneWithShapesIsNot() => Assert.False(PictureRating.IsFlat(Enumerable.Range(0, 50).Select(index => index % 2 * 0.08f).ToArray()));

        [Fact]
        public void NothingReadIsNotJudged() => Assert.False(PictureRating.IsFlat(Array.Empty<float>()));
    }
}
