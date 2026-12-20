// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.TagManager;

namespace Zetori.Tests.TagManager
{
    public sealed class TagControlPolicyTests
    {
        private const int InputCount = 10;

        [Fact]
        public void HostingAPrivateInfectionRoomWithTakeControlHoldsTheTags()
        {
            TagControlPolicy policy = Hosting().Policy;
            Assert.True(policy.CanControl);
            Assert.True(policy.Active);
            Assert.True(policy.HoldsTags);
            Assert.True(policy.HandlesPlayerLeaving);
        }

        [Fact]
        public void NothingIsManipulatedWhileTagManagerAndAutoRefAreOff()
        {
            int checkedCases = AssertNoneManipulate(inputs => !inputs.TakeControl && !inputs.Refereed);
            Assert.True(checkedCases > 0);
        }

        [Fact]
        public void NothingIsManipulatedInAPublicRoom()
        {
            int checkedCases = AssertNoneManipulate(inputs => !inputs.PrivateRoom);
            Assert.True(checkedCases > 0);
        }

        [Fact]
        public void NothingIsManipulatedByAClientThatIsNotMaster()
        {
            int checkedCases = AssertNoneManipulate(inputs => !inputs.Master);
            Assert.True(checkedCases > 0);
        }

        [Fact]
        public void NothingIsManipulatedOutsideAnInfectionRoom()
        {
            int checkedCases = AssertNoneManipulate(inputs => !inputs.InfectionRoom);
            Assert.True(checkedCases > 0);
        }

        [Fact]
        public void NothingIsManipulatedWhileAReplayPlays()
        {
            int checkedCases = AssertNoneManipulate(inputs => inputs.Replaying);
            Assert.True(checkedCases > 0);
        }

        [Fact]
        public void NothingIsManipulatedOutsideARoom()
        {
            int checkedCases = AssertNoneManipulate(inputs => !inputs.InRoom);
            Assert.True(checkedCases > 0);
        }

        [Fact]
        public void LosingMasterStopsEveryManipulationAtOnce()
        {
            int stopped = 0;
            foreach (Inputs inputs in EveryCombination().Where(inputs => inputs.Master))
            {
                bool manipulated = Manipulates(inputs.Policy);
                inputs.Master = false;
                Assert.False(Manipulates(inputs.Policy), inputs.Describe());
                if (manipulated) stopped++;
            }
            Assert.True(stopped > 0);
        }

        [Fact]
        public void EnteringAPublicLobbyStopsEveryManipulationAtOnce()
        {
            int stopped = 0;
            foreach (Inputs inputs in EveryCombination().Where(inputs => inputs.PrivateRoom))
            {
                bool manipulated = Manipulates(inputs.Policy);
                inputs.PrivateRoom = false;
                Assert.False(Manipulates(inputs.Policy), inputs.Describe());
                if (manipulated) stopped++;
            }
            Assert.True(stopped > 0);
        }

        [Fact]
        public void RegainingMasterInAPrivateRoomResumesControl()
        {
            Inputs inputs = Hosting();
            inputs.Master = false;
            Assert.False(inputs.Policy.HoldsTags);
            inputs.Master = true;
            Assert.True(inputs.Policy.HoldsTags);
            Assert.True(inputs.Policy.HandlesPlayerLeaving);
        }

        [Fact]
        public void TheGamesOwnDepartureHandlingRunsWheneverZetoriDoesNotHoldTheTags()
        {
            foreach (Inputs inputs in EveryCombination())
                Assert.Equal(inputs.Policy.HoldsTags, inputs.Policy.HandlesPlayerLeaving);
        }

        [Fact]
        public void ADepartureInAPublicTagRoundIsNeverTakenOverWhateverTheRoundHolds()
        {
            foreach (Inputs inputs in EveryCombination().Where(inputs => inputs.InRoom && inputs.InfectionRoom && !inputs.PrivateRoom))
                Assert.False(inputs.Policy.HandlesPlayerLeaving, inputs.Describe());
        }

        [Fact]
        public void ADepartureAsANonMasterWithTagManagerOnIsNeverTakenOver()
        {
            Inputs inputs = Hosting();
            inputs.Master = false;
            Assert.False(inputs.Policy.HandlesPlayerLeaving);
        }

        [Fact]
        public void ADepartureWithTagManagerOffIsNeverTakenOver()
        {
            Inputs inputs = Hosting();
            inputs.TakeControl = false;
            Assert.False(inputs.Policy.HandlesPlayerLeaving);
        }

        [Fact]
        public void AutoRefHoldsTheTagsInAPrivateRoomWithoutTakeControl()
        {
            Inputs inputs = Hosting();
            inputs.TakeControl = false;
            inputs.Refereed = true;
            Assert.True(inputs.Policy.HoldsTags);
            Assert.True(inputs.Policy.BlocksLocalTags);
            Assert.True(inputs.Policy.HandlesPlayerLeaving);
        }

        [Fact]
        public void AutoRefLeavesLocalTagsAloneOnceItCannotControl()
        {
            Inputs inputs = Hosting();
            inputs.Refereed = true;
            inputs.Master = false;
            Assert.False(inputs.Policy.BlocksLocalTags);
            inputs.Master = true;
            inputs.PrivateRoom = false;
            Assert.False(inputs.Policy.BlocksLocalTags);
        }

        [Fact]
        public void MeFirstEachRoundBiasesThePickWhileTheGameKeepsRunningTheRound()
        {
            Inputs inputs = Hosting();
            inputs.LocalFirst = true;
            TagControlPolicy policy = inputs.Policy;
            Assert.True(policy.PicksLocalFirst);
            Assert.False(policy.HoldsTags);
            Assert.False(policy.HandlesPlayerLeaving);
            Assert.False(policy.BlocksLocalTags);
            Assert.False(policy.BlocksPlayerTags);
        }

        [Fact]
        public void MeFirstEachRoundIsLeftToTheGameInPublicRoomsAndWithoutMaster()
        {
            Inputs inputs = Hosting();
            inputs.LocalFirst = true;
            inputs.PrivateRoom = false;
            Assert.False(inputs.Policy.PicksLocalFirst);
            inputs.PrivateRoom = true;
            inputs.Master = false;
            Assert.False(inputs.Policy.PicksLocalFirst);
            inputs.Master = true;
            inputs.TakeControl = false;
            Assert.False(inputs.Policy.PicksLocalFirst);
        }

        [Fact]
        public void AutoRefStillHoldsTheTagsWhenMeFirstEachRoundIsOn()
        {
            Inputs inputs = Hosting();
            inputs.LocalFirst = true;
            inputs.TakeControl = false;
            inputs.Refereed = true;
            Assert.True(inputs.Policy.HoldsTags);
            Assert.True(inputs.Policy.PicksLocalFirst);
        }

        [Fact]
        public void PlayerTagsAreBlockedOnlyWhileTheTagsAreHeld()
        {
            Inputs inputs = Hosting();
            inputs.PlayerTags = false;
            Assert.True(inputs.Policy.BlocksPlayerTags);
            Assert.True(inputs.Policy.BlocksLocalTags);
            inputs.PlayerTags = true;
            Assert.False(inputs.Policy.BlocksPlayerTags);
            inputs.RefereeOnly = true;
            Assert.True(inputs.Policy.BlocksPlayerTags);
            inputs.PrivateRoom = false;
            Assert.False(inputs.Policy.BlocksPlayerTags);
            Assert.False(inputs.Policy.BlocksLocalTags);
        }

        private static Inputs Hosting() => new Inputs
        {
            InRoom = true,
            PrivateRoom = true,
            Master = true,
            InfectionRoom = true,
            TakeControl = true
        };

        private static bool Manipulates(TagControlPolicy policy) =>
            policy.Active
            || policy.HoldsTags
            || policy.BlocksPlayerTags
            || policy.BlocksLocalTags
            || policy.HandlesPlayerLeaving
            || policy.PicksLocalFirst;

        private static int AssertNoneManipulate(Func<Inputs, bool> excluded)
        {
            int checkedCases = 0;
            foreach (Inputs inputs in EveryCombination().Where(excluded))
            {
                Assert.False(Manipulates(inputs.Policy), inputs.Describe());
                checkedCases++;
            }
            return checkedCases;
        }

        private static IEnumerable<Inputs> EveryCombination()
        {
            for (int bits = 0; bits < 1 << InputCount; bits++)
                yield return new Inputs
                {
                    Replaying = Bit(bits, 0),
                    InRoom = Bit(bits, 1),
                    PrivateRoom = Bit(bits, 2),
                    Master = Bit(bits, 3),
                    InfectionRoom = Bit(bits, 4),
                    TakeControl = Bit(bits, 5),
                    Refereed = Bit(bits, 6),
                    LocalFirst = Bit(bits, 7),
                    RefereeOnly = Bit(bits, 8),
                    PlayerTags = Bit(bits, 9)
                };
        }

        private static bool Bit(int bits, int index) => (bits & (1 << index)) != 0;

        private sealed class Inputs
        {
            public bool Replaying { get; set; }

            public bool InRoom { get; set; }

            public bool PrivateRoom { get; set; }

            public bool Master { get; set; }

            public bool InfectionRoom { get; set; }

            public bool TakeControl { get; set; }

            public bool Refereed { get; set; }

            public bool LocalFirst { get; set; }

            public bool RefereeOnly { get; set; }

            public bool PlayerTags { get; set; }

            public TagControlPolicy Policy => new TagControlPolicy(
                Replaying,
                InRoom,
                PrivateRoom,
                Master,
                InfectionRoom,
                TakeControl,
                Refereed,
                LocalFirst,
                RefereeOnly,
                PlayerTags);

            public string Describe() =>
                $"replaying={Replaying} inRoom={InRoom} private={PrivateRoom} master={Master} infection={InfectionRoom} " +
                $"takeControl={TakeControl} refereed={Refereed} localFirst={LocalFirst} refereeOnly={RefereeOnly} playerTags={PlayerTags}";
        }
    }
}
