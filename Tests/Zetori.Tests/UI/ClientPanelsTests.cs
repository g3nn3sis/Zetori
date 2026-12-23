// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Functions;
using Zetori.History.Social;
using Zetori.UI;
using Zetori.UI.InGame.Pages;

namespace Zetori.Tests.UI
{
    public sealed class ClientPanelsTests
    {
        [Fact]
        public void AllPanelsHaveOneDefaultSlotAndDistinctSavedKeys()
        {
            var panels = PanelCatalog.Columns.SelectMany(column => column).ToArray();
            Assert.Equal(Enumerable.Range(0, (int)PanelId.Count).Select(i => (PanelId)i), panels.OrderBy(id => id));
            Assert.Equal(panels.Length, panels.Select(PanelCatalog.PositionKey).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.All(panels, id => Assert.NotEmpty(PanelCatalog.Description(id)));
        }

        [Fact]
        public void HeadsetTabsHoldEveryHeadsetPanelOnce()
        {
            var headsetPanels = Enumerable.Range(0, (int)PanelId.Count).Select(i => (PanelId)i)
                .Where(id => !PanelCatalog.DesktopOnly(id) && !PanelCatalog.IsAutoRefPart(id));
            var tabbed = InGameHomeTabs.All.SelectMany(tab => tab.Panels).OrderBy(id => id);
            Assert.Equal(headsetPanels, tabbed);
        }

        [Fact]
        public void HeadsetTabsStayShortEnoughForTheRail()
        {
            Assert.InRange(InGameHomeTabs.All.Length, 1, 8);
            Assert.All(InGameHomeTabs.All, tab => Assert.InRange(tab.Panels.Length, 1, 4));
        }

        [Fact]
        public void KeyboardFlightIsTheOnlyThingAHeadsetSessionDropsFromTheWindow()
        {
            var dropped = Enumerable.Range(0, (int)PanelId.Count).Select(i => (PanelId)i)
                .Where(id => (PanelCatalog.Reach(id) & FunctionReach.Headset) == 0).ToArray();
            Assert.Equal(new[] { PanelId.Wasd, PanelId.FreecamCamera }, dropped);
            Assert.All(dropped, id => Assert.True(PanelCatalog.DesktopOnly(id)));
        }

        [Fact]
        public void EveryPanelReachesTheDesktop() =>
            Assert.All(Enumerable.Range(0, (int)PanelId.Count), i => Assert.True((PanelCatalog.Reach((PanelId)i) & FunctionReach.Desktop) != 0));

        [Theory]
        [InlineData((int)PanelId.Performance)]
        [InlineData((int)PanelId.Community)]
        [InlineData((int)PanelId.Replay)]
        public void ClientPanelsAvailableInHeadset(int index)
        {
            var id = (PanelId)index;
            Assert.False(PanelCatalog.DesktopOnly(id));
            Assert.False(PanelCatalog.OpensHidden(id));
        }

        [Fact]
        public void PinsUseExactIdsAndForgetPlayersOnClear()
        {
            SessionPins.Toggle("abc");
            SessionPins.Toggle(null);
            Assert.True(SessionPins.Contains("abc"));
            Assert.False(SessionPins.Contains("ABC"));
            Assert.False(SessionPins.Contains(null));
            SessionPins.Toggle("abc");
            Assert.False(SessionPins.Contains("abc"));
            SessionPins.Toggle("xyz");
            SessionPins.Clear();
            Assert.False(SessionPins.Contains("xyz"));
        }

        [Fact]
        public void RoomInvitesRoundTripWithoutGuessingAtUnrelatedText()
        {
            Assert.Equal("PLAY42", RoomInvite.Read(RoomInvite.Create("PLAY42"), 12));
            Assert.Equal("PLAY42", RoomInvite.Read(" play42 ", 12));
            Assert.Null(RoomInvite.Read("Gorilla Tag room: ", 12));
            Assert.Null(RoomInvite.Read("one two", 12));
            Assert.Null(RoomInvite.Read("1234567890123", 12));
            Assert.Null(RoomInvite.Read("https://site", 12));
        }
    }
}
