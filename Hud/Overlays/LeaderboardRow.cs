// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Hud.Overlays
{
    internal readonly struct LeaderboardRow
    {
        internal LeaderboardRow(string number, string name, bool tagged, bool selected, bool showFps, int fps, bool showIcon, Sprite? icon)
        {
            Number = number;
            Name = name;
            Tagged = tagged;
            Selected = selected;
            ShowFps = showFps;
            Fps = fps;
            ShowIcon = showIcon;
            Icon = icon;
        }

        internal string Number { get; }

        internal string Name { get; }

        internal bool Tagged { get; }

        internal bool Selected { get; }

        internal bool ShowFps { get; }

        internal int Fps { get; }

        internal bool ShowIcon { get; }

        internal Sprite? Icon { get; }
    }
}
