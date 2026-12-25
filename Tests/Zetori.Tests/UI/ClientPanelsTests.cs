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
        public void DesktopColumnsMatchTheChosenDefaultLayout()
        {
            PanelId[][] shown = Array.ConvertAll(PanelCatalog.Columns, column => Array.FindAll(column, id => !PanelCatalog.OpensHidden(id) && (PanelCatalog.Reach(id) & FunctionReach.Desktop) != 0));
            Assert.Equal(new[]
            {
                new[] { PanelId.Main, PanelId.Player, PanelId.Wasd, PanelId.MapLoader },
                new[] { PanelId.Zfx, PanelId.ZfxEffects, PanelId.Sky, PanelId.LookPresets, PanelId.Time },
                new[] { PanelId.Camera, PanelId.Framing, PanelId.FreecamCamera, PanelId.Web, PanelId.Replay, PanelId.ReplayLibrary, PanelId.Export, PanelId.CameraPath },
                new[] { PanelId.Nametag, PanelId.Leaderboard, PanelId.Scoreboard, PanelId.KillFeed, PanelId.ClosestLava, PanelId.MiniMap },
                new[] { PanelId.AutoRef, PanelId.TagManager, PanelId.Voice, PanelId.Soundboard, PanelId.Mixer, PanelId.Obs },
                new[] { PanelId.Presets, PanelId.PlayerSettings, PanelId.Theme, PanelId.Notifications, PanelId.Keybinds, PanelId.Performance }
            }, shown);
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
            Assert.All(InGameHomeTabs.All, tab => Assert.InRange(tab.Panels.Length, 1, 5));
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
        public void CheatAlertsIsTheOnlyPanelADesktopSessionDrops()
        {
            var dropped = Enumerable.Range(0, (int)PanelId.Count).Select(i => (PanelId)i)
                .Where(id => (PanelCatalog.Reach(id) & FunctionReach.Desktop) == 0);
            Assert.Equal(new[] { PanelId.CheatAlerts }, dropped);
        }

        [Theory]
        [InlineData((int)PanelId.Performance)]
        [InlineData((int)PanelId.Replay)]
        [InlineData((int)PanelId.LookPresets)]
        [InlineData((int)PanelId.ZfxEffects)]
        public void ClientPanelsAvailableInHeadset(int index)
        {
            var id = (PanelId)index;
            Assert.False(PanelCatalog.DesktopOnly(id));
            Assert.False(PanelCatalog.OpensHidden(id));
        }

        [Fact]
        public void SimpleModeHidesOnlyTheAgreedPanels()
        {
            var hidden = Enumerable.Range(0, (int)PanelId.Count).Select(i => (PanelId)i)
                .Where(PanelCatalog.AdvancedOnly).ToHashSet();
            Assert.Equal(new[]
            {
                PanelId.Wasd, PanelId.Web, PanelId.CameraPath, PanelId.ClosestLava, PanelId.ZfxEffects, PanelId.LookPresets,
                PanelId.AutoRef, PanelId.AutoRefMatch, PanelId.AutoRefTeams, PanelId.AutoRefRules, PanelId.AutoRefFlags,
                PanelId.TagManager, PanelId.Voice, PanelId.Soundboard, PanelId.Mixer, PanelId.CheatAlerts,
                PanelId.Keybinds, PanelId.Performance, PanelId.Presets
            }.OrderBy(id => id), hidden.OrderBy(id => id));
        }

        [Fact]
        public void EveryHeadsetTabKeepsSomethingInSimpleMode() =>
            Assert.All(InGameHomeTabs.All, tab => Assert.Contains(tab.Panels, id => !PanelCatalog.AdvancedOnly(id)));

        [Fact]
        public void PinsUseExactIds()
        {
            SessionPins.Toggle("abc");
            SessionPins.Toggle(null);
            Assert.True(SessionPins.Contains("abc"));
            Assert.False(SessionPins.Contains("ABC"));
            Assert.False(SessionPins.Contains(null));
            SessionPins.Toggle("abc");
            Assert.False(SessionPins.Contains("abc"));
        }
    }
}
