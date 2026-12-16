// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player.Lobbies;

namespace Zetori.Tests.Player.Lobbies
{
    public sealed class LobbyRequestTests
    {
        private const string Target = "forest;DEFAULT;Infection;;";

        [Fact]
        public void HopWaitsForDisconnectThenMakesExactlyOneRequest()
        {
            var request = new LobbyRequest("FIRST", Target, 0);
            Assert.Equal(LobbyRequest.Action.Wait, request.Advance(0, false, "FIRST", Target));
            Assert.Equal(LobbyRequest.Action.Wait, request.Advance(1, false, "", ""));
            Assert.Equal(LobbyRequest.Action.Join, request.Advance(2, true, "", ""));
            Assert.Equal(LobbyRequest.Action.Wait, request.Advance(2.1f, true, "", ""));
            Assert.Equal(LobbyRequest.Action.Wait, request.Advance(3, false, "", ""));
            Assert.Equal(LobbyRequest.Action.Joined, request.Advance(5, false, "SECOND", Target));
            Assert.Equal(LobbyRequest.Action.Wait, request.Advance(6, true, "", ""));
        }

        [Fact]
        public void MatchmakingMayReturnTheSameLobby()
        {
            var request = new LobbyRequest("FIRST", Target, 0);
            Assert.Equal(LobbyRequest.Action.Join, request.Advance(1, true, "", ""));
            Assert.Equal(LobbyRequest.Action.SameRoom, request.Advance(3, false, "FIRST", Target));
        }

        [Fact]
        public void AnotherRoomTakingOverCancelsThePendingJoin()
        {
            var request = new LobbyRequest("FIRST", Target, 0);
            Assert.Equal(LobbyRequest.Action.OtherRoom, request.Advance(1, false, "PRIVATE", Target));
            Assert.Equal(LobbyRequest.Action.Wait, request.Advance(2, true, "", ""));
        }

        [Fact]
        public void WrongModeCannotCountAsASuccess()
        {
            var request = new LobbyRequest("", Target, 0);
            Assert.Equal(LobbyRequest.Action.Join, request.Advance(0, true, "", ""));
            Assert.Equal(LobbyRequest.Action.OtherRoom, request.Advance(1, false, "PUBLIC", "forest;DEFAULT;Casual;;"));
        }

        [Fact]
        public void ExpiredDisconnectNeverJoins()
        {
            var request = new LobbyRequest("FIRST", Target, 10);
            Assert.Equal(LobbyRequest.Action.TimedOut, request.Advance(31, true, "", ""));
            Assert.Equal(LobbyRequest.Action.Wait, request.Advance(32, true, "", ""));
        }

        [Fact]
        public void ARejectedRequestIsNotRetried()
        {
            var request = new LobbyRequest("", Target, 0);
            Assert.Equal(LobbyRequest.Action.Join, request.Advance(0, true, "", ""));
            Assert.Equal(LobbyRequest.Action.Failed, request.Advance(3, true, "", ""));
            Assert.Equal(LobbyRequest.Action.Wait, request.Advance(4, true, "", ""));
        }
    }
}
