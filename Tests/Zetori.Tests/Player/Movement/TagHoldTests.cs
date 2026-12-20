// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player.Movement;

namespace Zetori.Tests.Player.Movement
{
    public sealed class TagHoldTests
    {
        private const float Now = 100f;
        private const float DefaultFlightSpeed = 10f;
        private const float FastestFlightSpeed = 35f;

        [Fact]
        public void TagsAreNeverHeldWithoutZetoriMovement()
        {
            var hold = new TagHold();
            Assert.False(hold.IsActive(0f));
            Assert.False(hold.IsActive(Now));
        }

        [Fact]
        public void ATeleportHoldsTagsUntilThePositionHasSynced()
        {
            var hold = new TagHold();
            hold.Teleported(Now);
            Assert.True(hold.IsActive(Now));
            Assert.True(hold.IsActive(Now + 0.9f));
            Assert.False(hold.IsActive(Now + 1.1f));
        }

        [Fact]
        public void AFrozenBodyHoldsTagsWhileItIsSentAndBrieflyAfter()
        {
            var hold = new TagHold();
            hold.SentFrozenBody(Now);
            hold.SentFrozenBody(Now + 0.5f);
            Assert.True(hold.IsActive(Now + 1.4f));
            Assert.False(hold.IsActive(Now + 1.6f));
        }

        [Fact]
        public void OnlyFlightFasterThanTheSyncHoldsTags()
        {
            var hold = new TagHold();
            hold.Flew(DefaultFlightSpeed, Now);
            Assert.False(hold.IsActive(Now));
            hold.Flew(FastestFlightSpeed, Now);
            Assert.True(hold.IsActive(Now + 0.4f));
            Assert.False(hold.IsActive(Now + 0.6f));
        }

        [Fact]
        public void AShorterHoldNeverEndsALongerOne()
        {
            var hold = new TagHold();
            hold.Teleported(Now);
            hold.Flew(FastestFlightSpeed, Now);
            Assert.True(hold.IsActive(Now + 0.9f));
        }
    }
}
