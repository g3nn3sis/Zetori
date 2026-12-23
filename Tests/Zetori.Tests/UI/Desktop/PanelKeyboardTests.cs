// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.Tests.UI.Desktop
{
    public sealed class PanelKeyboardTests
    {
        private readonly PanelKeyboard keyboard = new PanelKeyboard();
        private readonly object home = new object();
        private readonly object replay = new object();

        [Theory]
        [InlineData(NavigationCommand.Activate)]
        [InlineData(NavigationCommand.Increase)]
        [InlineData(NavigationCommand.Decrease)]
        public void MouseSelectionDoesNotGiveActionsToTheClickedControl(object command)
        {
            var action = (NavigationCommand)command;
            keyboard.Observe(home, 1, true);
            Assert.False(keyboard.Accept(home, 1, action, false));
            Assert.True(keyboard.Accept(home, 2, NavigationCommand.Next, false));
            Assert.True(keyboard.Accept(home, 2, action, false));
            keyboard.Observe(home, 3, false);
            keyboard.Observe(home, 3, true);
            Assert.False(keyboard.Accept(home, 3, action, false));
        }

        [Fact]
        public void NavigationBelongsOnlyToTheLastPanelTabbedInto()
        {
            Assert.True(keyboard.Accept(home, 1, NavigationCommand.Next, false));
            Assert.True(keyboard.Accept(replay, 2, NavigationCommand.Previous, false));
            keyboard.Observe(home, 2, false);
            Assert.False(keyboard.Accept(home, 2, NavigationCommand.Activate, false));
            Assert.True(keyboard.Accept(replay, 2, NavigationCommand.Activate, false));
            Assert.True(keyboard.Accept(replay, 2, NavigationCommand.Cancel, false));
            Assert.False(keyboard.Active(2));
        }

        [Fact]
        public void TabLeavesTheTextFieldInChargeOfAdvancingExactlyOnce()
        {
            Assert.False(keyboard.Accept(home, 1, NavigationCommand.Next, true));
            Assert.False(keyboard.Accept(home, 1, NavigationCommand.Activate, true));
            Assert.True(keyboard.Accept(home, 2, NavigationCommand.Activate, false));
            Assert.False(keyboard.Accept(home, 2, NavigationCommand.Cancel, true));
            Assert.False(keyboard.Active(2));
        }

        [Fact]
        public void EnterFollowsTheTabbedResultOnlyWhileTheSearchPanelOwnsFocus()
        {
            var search = new object();
            Assert.False(keyboard.Owns(search, 3));
            Assert.False(keyboard.Accept(search, 3, NavigationCommand.Next, true));
            Assert.True(keyboard.Owns(search, 4));
            Assert.True(keyboard.Accept(search, 4, NavigationCommand.Activate, false));
            keyboard.Observe(search, 4, false);
            Assert.False(keyboard.Owns(search, 4));
        }

        [Fact]
        public void APanelThatStopsDrawingCannotReclaimNavigationAfterReopening()
        {
            Assert.True(keyboard.Accept(home, 10, NavigationCommand.Next, false));
            keyboard.Observe(home, 11, true);
            Assert.True(keyboard.Active(12));
            Assert.False(keyboard.Active(13));
            keyboard.Observe(home, 13, true);
            Assert.False(keyboard.Accept(home, 13, NavigationCommand.Increase, false));
        }
    }
}
