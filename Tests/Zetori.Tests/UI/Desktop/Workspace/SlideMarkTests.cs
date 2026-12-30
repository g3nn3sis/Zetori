// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.Tests.UI.Desktop.Workspace
{
    public sealed class SlideMarkTests
    {
        private const float Frame = 1f / 60f;
        private readonly SlideMark mark = new SlideMark();
        private int frame;

        [Fact]
        public void TheFirstChoiceIsMarkedAtOnce()
        {
            Draw(1, 0, 10);
            Assert.Equal((1f, 0f, 10f), (mark.Level, mark.Area.Top, mark.Area.Bottom));
        }

        [Fact]
        public void ItStretchesTowardsTheNextChoiceAndThenShrinks()
        {
            Draw(1, 0, 10);
            float longest = 0, before = 0;
            for (int i = 0; i < 40; i++)
            {
                Draw(2, 100, 110);
                Assert.True(mark.Area.Top >= before);
                before = mark.Area.Top;
                longest = Math.Max(longest, mark.Area.Bottom - mark.Area.Top);
            }
            Assert.True(longest > 30);
            Assert.Equal((100f, 110f, false), (mark.Area.Top, mark.Area.Bottom, mark.Moving));
        }

        [Fact]
        public void AMovedLayoutTakesItAlong()
        {
            Draw(1, 0, 10);
            Draw(1, 50, 60);
            Assert.Equal((50f, false), (mark.Area.Top, mark.Moving));
        }

        [Fact]
        public void ItFadesWhenNothingIsChosen()
        {
            Draw(1, 0, 10);
            mark.Step(Frame, ++frame, false);
            mark.Step(Frame, ++frame, false);
            Assert.InRange(mark.Level, 0.5f, 0.99f);
            for (int i = 0; i < 20; i++) mark.Step(Frame, ++frame, false);
            Assert.Equal(0f, mark.Level);
        }

        [Fact]
        public void ComingBackLaterStartsWhereTheChoiceIs()
        {
            Draw(1, 0, 10);
            frame += 100;
            Draw(2, 100, 110);
            Assert.Equal((100f, false), (mark.Area.Top, mark.Moving));
        }

        private void Draw(int key, float top, float bottom)
        {
            mark.Step(Frame, ++frame, false);
            mark.Aim(key, 0, top, 50, bottom);
        }
    }
}
