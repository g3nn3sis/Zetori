// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Mic;

namespace Zetori.Tests.Mic
{
    public sealed class MicHoldTests
    {
        [Fact]
        public void NothingPlayedNeverMutesTheUser()
        {
            var hold = new MicHold();
            hold.Update(false, true, false);
            Assert.False(hold.Engaged);
            Assert.False(hold.MutesInput);
        }

        [Fact]
        public void PlayingMutesAUserWhoIsNotTalking()
        {
            var hold = new MicHold();
            hold.Update(true, false, false);
            Assert.True(hold.MutesInput);
        }

        [Fact]
        public void StaysMutedAfterPlaybackUntilTransmissionStops()
        {
            var hold = new MicHold();
            hold.Update(true, true, false);
            hold.Update(false, true, false);
            Assert.True(hold.MutesInput);
            hold.Update(false, true, false);
            Assert.True(hold.MutesInput);
            hold.Update(false, false, false);
            Assert.False(hold.Engaged);
            Assert.False(hold.MutesInput);
        }

        [Fact]
        public void TransmittingAgainAfterReleaseDoesNotMute()
        {
            var hold = new MicHold();
            hold.Update(true, true, false);
            hold.Update(false, false, false);
            hold.Update(false, true, false);
            Assert.False(hold.MutesInput);
        }

        [Fact]
        public void AllChatIsNeverMuted()
        {
            var hold = new MicHold();
            hold.Update(true, true, true);
            Assert.False(hold.MutesInput);
            hold.Update(false, true, true);
            Assert.False(hold.MutesInput);
            hold.Update(false, false, true);
            Assert.False(hold.MutesInput);
        }

        [Fact]
        public void HoldingPushToTalkLetsTheVoiceThrough()
        {
            var hold = new MicHold();
            hold.Update(true, true, false);
            hold.Update(true, true, true);
            Assert.False(hold.MutesInput);
            hold.Update(true, true, false);
            Assert.True(hold.MutesInput);
        }

        [Fact]
        public void ReleasingPushToTalkAfterPlaybackMutesAgain()
        {
            var hold = new MicHold();
            hold.Update(true, true, true);
            hold.Update(false, true, true);
            hold.Update(false, true, false);
            Assert.True(hold.MutesInput);
        }
    }
}
