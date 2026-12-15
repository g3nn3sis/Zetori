// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Base.Config.Keys;

namespace Zetori.Tests.Base.Config.Keys
{
    public sealed class ListeningBindTests
    {
        private const string Bind = "Next Player";

        [Fact]
        public void NothingListensToBeginWith()
        {
            var listening = new ListeningBind();
            Assert.False(listening.Active);
            Assert.False(listening.Abandoned(10));
        }

        [Fact]
        public void ListeningLastsWhileTheRebindButtonKeepsBeingDrawn()
        {
            var listening = new ListeningBind();
            listening.Start(Bind, 5);
            Assert.False(listening.Abandoned(6));
            Assert.True(listening.Keep(Bind, 6));
            Assert.False(listening.Abandoned(7));
            Assert.True(listening.Abandoned(8));
        }

        [Fact]
        public void DrawingAnotherRebindButtonDoesNotKeepIt()
        {
            var listening = new ListeningBind();
            listening.Start(Bind, 5);
            Assert.False(listening.Keep("Previous Player", 6));
            Assert.True(listening.Abandoned(7));
        }

        [Fact]
        public void StoppingEndsIt()
        {
            var listening = new ListeningBind();
            listening.Start(Bind, 5);
            listening.Stop();
            Assert.False(listening.Active);
            Assert.False(listening.Is(Bind));
        }
    }
}
