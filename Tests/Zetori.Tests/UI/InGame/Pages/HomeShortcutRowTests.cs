// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.InGame.Pages;

namespace Zetori.Tests.UI.InGame.Pages
{
    public sealed class HomeShortcutRowTests
    {
        [Fact]
        public void ContextOnlyAppearsDuringAnActivity()
        {
            var row = new HomeShortcutRow(HomeShortcut.Context, HomeShortcut.Off, HomeShortcut.Off);
            Assert.True(row.Resolve(false, false, false).Empty);
            Assert.Equal(HomeShortcut.Host, row.Resolve(false, false, true).First);
            Assert.Equal(HomeShortcut.Players, row.Resolve(false, true, true).First);
            Assert.Equal(HomeShortcut.Replay, row.Resolve(true, true, true).First);
        }

        [Fact]
        public void ExplicitPinsKeepTheirOrderAndAppearOnce()
        {
            var row = new HomeShortcutRow(HomeShortcut.Context, HomeShortcut.Replay, HomeShortcut.Replay);
            HomeShortcutRow resolved = row.Resolve(true, true, true);
            Assert.Equal(HomeShortcut.Players, resolved.First);
            Assert.Equal(HomeShortcut.Replay, resolved.Second);
            Assert.Equal(HomeShortcut.Off, resolved.Third);
            Assert.Equal(HomeShortcut.Off, row.Resolve(true, false, false).First);
        }
    }
}
