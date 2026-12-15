// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame.Pages
{
    internal readonly struct HomeShortcutRow
    {
        internal readonly HomeShortcut First;
        internal readonly HomeShortcut Second;
        internal readonly HomeShortcut Third;

        internal HomeShortcutRow(HomeShortcut first, HomeShortcut second, HomeShortcut third)
        {
            First = first;
            Second = second == first ? HomeShortcut.Off : second;
            Third = third == first || third == second ? HomeShortcut.Off : third;
        }

        internal bool Empty => First == HomeShortcut.Off && Second == HomeShortcut.Off && Third == HomeShortcut.Off;

        internal bool Contains(HomeShortcut target) => First == target || Second == target || Third == target;

        internal HomeShortcutRow Resolve(bool replay, bool spectating, bool hosting)
        {
            HomeShortcut target = HomeShortcut.Off;
            if (replay && !Contains(HomeShortcut.Replay)) target = HomeShortcut.Replay;
            else if (spectating && !Contains(HomeShortcut.Players)) target = HomeShortcut.Players;
            else if (hosting && !Contains(HomeShortcut.Host)) target = HomeShortcut.Host;
            return new HomeShortcutRow(
                First == HomeShortcut.Context ? target : First,
                Second == HomeShortcut.Context ? target : Second,
                Third == HomeShortcut.Context ? target : Third);
        }
    }
}
