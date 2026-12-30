// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.App;

namespace Zetori.Tests.UI.Desktop.App
{
    public sealed class CardFlowTests
    {
        [Theory]
        [InlineData(900f, 0, 8, 3)]
        [InlineData(889f, 0, 8, 2)]
        [InlineData(100f, 0, 8, 1)]
        [InlineData(900f, 4, 8, 4)]
        [InlineData(900f, 0, 2, 2)]
        [InlineData(900f, 0, 0, 1)]
        public void ColumnsFitTheWidthTheChoiceAndTheCards(float width, int chosen, int cards, int expected) =>
            Assert.Equal(expected, CardFlow.Fitting(width, 290f, 10f, chosen, cards));

        [Fact]
        public void EachCardGoesUnderTheShortestColumn()
        {
            var flow = new CardFlow();
            float[] heights = { 300f, 100f, 200f, 50f, 80f };
            flow.Assign(heights, 3, 10f);
            Assert.Equal(new[] { 0, 1, 2, 1, 1 }, flow.Columns);
            Assert.Equal(300f, flow.Stack(heights, 10f));
            Assert.Equal(new[] { 0f, 0f, 0f, 110f, 170f }, flow.Tops);
        }

        [Fact]
        public void AGrowingCardPushesItsOwnColumnAndKeepsEveryOtherInPlace()
        {
            var flow = new CardFlow();
            float[] heights = { 100f, 100f, 100f, 100f };
            flow.Assign(heights, 2, 10f);
            heights[0] = 500f;
            Assert.Equal(610f, flow.Stack(heights, 10f));
            Assert.Equal(new[] { 0, 1, 0, 1 }, flow.Columns);
            Assert.Equal(new[] { 0f, 0f, 510f, 110f }, flow.Tops);
        }

        [Fact]
        public void AnEmptyPageHasNoHeight()
        {
            var flow = new CardFlow();
            flow.Assign(Array.Empty<float>(), 1, 10f);
            Assert.Equal(0f, flow.Stack(Array.Empty<float>(), 10f));
        }
    }
}
