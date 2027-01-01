// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop
{
    internal interface IStripSurface : IControlSurface
    {
        void BeginStrip(SwipeStrip shown);

        void EndStrip();

        void StripScroller(SwipeStrip scrolled);

        void Tab(string title, int icon, bool selected, Action onClick);

        void Tile(string name, bool selected, Thumbnail thumbnail, Action select, bool enabled);
    }
}
