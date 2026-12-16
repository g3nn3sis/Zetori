// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.SoundPacks;

namespace Zetori.Tests.SoundPacks
{
    public sealed class RoundSoundsTests
    {
        [Fact]
        public void OnlyTheNextTagAfterAnEndCueStartsARound()
        {
            var sounds = new RoundSounds();
            var room = new object();
            Assert.Equal(PackCue.Tag, sounds.Observe(0, room, 1f));
            Assert.Equal(PackCue.RoundEnd, sounds.Observe(2, room, 2f));
            Assert.Null(sounds.Observe(1, room, 3f));
            Assert.Equal(PackCue.RoundStart, sounds.Observe(0, room, 5f));
            Assert.Equal(PackCue.Tag, sounds.Observe(0, room, 6f));
        }

        [Fact]
        public void AStaleEndCueCannotAffectAnotherLobbyOrLaterTags()
        {
            var sounds = new RoundSounds();
            var room = new object();
            Assert.Null(sounds.Observe(2, null, 1f));
            sounds.Observe(2, room, 2f);
            Assert.Equal(PackCue.Tag, sounds.Observe(0, new object(), 4f));
            sounds.Observe(2, room, 5f);
            Assert.Equal(PackCue.Tag, sounds.Observe(0, room, 90f));
        }
    }
}
