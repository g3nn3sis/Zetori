// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Hud;

namespace Zetori.Tests.Hud
{
    public sealed class FormerHudStylesTests
    {
        private const string Saved =
            "[Scoreboard]\r\n# Default value: Broadcast\r\nStyle = Broadcast\r\nTeam A = Broadcast\r\n\r\n" +
            "[Leaderboard]\r\nStyle = Classic\r\n\r\n[Interface]\r\nStyle = Broadcast\r\n";

        [Theory]
        [InlineData(HudStyle.Glass)]
        [InlineData(HudStyle.Classic)]
        public void OnlyASavedBroadcastOverlayStyleIsReplaced(object replacement)
        {
            string renewed = FormerHudStyles.Renew(Saved, (HudStyle)replacement);

            Assert.Equal(Saved.Replace("\r\nStyle = Broadcast\r\nTeam", $"\r\nStyle = {replacement}\r\nTeam"), renewed);
        }

        [Theory]
        [InlineData("Leaderboard")]
        [InlineData("Scoreboard")]
        [InlineData("KillFeed")]
        [InlineData("ClosestLava")]
        public void EveryOverlayIsRenewed(string section) =>
            Assert.Equal($"[{section}]\nStyle = Glass", FormerHudStyles.Renew($"[{section}]\nStyle = Broadcast", HudStyle.Glass));

        [Fact]
        public void OtherStylesStayAsSaved()
        {
            const string settings = "[Scoreboard]\nStyle = League\n[KillFeed]\nStyle = Classic\n";

            Assert.Equal(settings, FormerHudStyles.Renew(settings, HudStyle.Glass));
        }
    }
}
