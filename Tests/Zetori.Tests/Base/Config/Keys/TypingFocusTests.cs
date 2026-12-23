// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Base.Config.Keys;

namespace Zetori.Tests.Base.Config.Keys
{
    public sealed class TypingFocusTests
    {
        private const string Field = "field-1";

        [Fact]
        public void NothingIsTypedInToBeginWith()
        {
            var focus = new TypingFocus();
            Assert.False(focus.Active(1));
        }

        [Fact]
        public void TypingLastsOnlyWhileTheFieldKeepsBeingDrawn()
        {
            var focus = new TypingFocus();
            focus.Report(Field, true, 5);
            Assert.True(focus.Active(5));
            Assert.True(focus.Active(6));
            Assert.False(focus.Active(7));
        }

        [Fact]
        public void OnlyTheFocusedFieldIsHeld()
        {
            var focus = new TypingFocus();
            focus.Report(Field, true, 5);
            Assert.True(focus.Holds(Field, 6));
            Assert.False(focus.Holds("field-2", 6));
            Assert.False(focus.Holds(Field, 7));
        }

        [Fact]
        public void PressingAwayFromTheFieldReleasesItUntilTypingFinishes()
        {
            var focus = new TypingFocus();
            focus.Report(Field, false, 5);
            focus.Press(6);
            Assert.True(focus.ReleaseRequested);
            Assert.True(focus.Finish(Field, Field));
            Assert.False(focus.ReleaseRequested);
        }

        [Fact]
        public void PressingOnTheFieldKeepsIt()
        {
            var focus = new TypingFocus();
            focus.Report(Field, true, 5);
            focus.Press(6);
            Assert.False(focus.ReleaseRequested);
        }

        [Fact]
        public void PressingWhenNotTypingReleasesNothing()
        {
            var focus = new TypingFocus();
            focus.Report(Field, false, 5);
            focus.Press(9);
            Assert.False(focus.ReleaseRequested);
        }
    }
}
