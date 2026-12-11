// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Hud.Overlays.League
{
    internal readonly struct LeaguePalette
    {
        private const int White = 0xFFFFFF;

        private LeaguePalette(int tile, int plate, int clock, int shadow, int ink, int teamA, int teamB)
        {
            Tile = Rgb(tile);
            Plate = Rgb(plate);
            Clock = Rgb(clock);
            Shadow = Rgb(shadow);
            Ink = Rgb(ink);
            TeamA = Rgb(teamA);
            TeamB = Rgb(teamB);
        }

        internal Color Tile { get; }

        internal Color Plate { get; }

        internal Color Clock { get; }

        internal Color Shadow { get; }

        internal Color Ink { get; }

        internal Color TeamA { get; }

        internal Color TeamB { get; }

        internal Color Paper => Color.white;

        internal static LeaguePalette Of(LeagueColors colors) => colors switch
        {
            LeagueColors.Crimson => new LeaguePalette(0xC8102E, 0xF9C4CB, 0x222222, 0x600816, 0x1A0A0D, 0xFFD447, White),
            LeagueColors.Emerald => new LeaguePalette(0x13A456, 0xBFF2CF, 0xF5B700, 0x0A4F2A, 0x0C1E13, White, 0xFFE066),
            LeagueColors.Violet => new LeaguePalette(0x7B3FE4, 0xD9C8FF, 0xFF5FA2, 0x3A1784, 0x160B2E, 0x6FE3FF, 0xFF9BD0),
            LeagueColors.Amber => new LeaguePalette(0xF29F05, 0xFFE3A3, 0x1F4FBF, 0x8A5200, 0x2A1A00, White, 0x3FA9F5),
            LeagueColors.Rose => new LeaguePalette(0xE8457C, 0xFFD1E0, 0x2C2C54, 0x82163E, 0x2A0A16, White, 0xFFE36E),
            LeagueColors.Teal => new LeaguePalette(0x0FA3A3, 0xB8F0EE, 0xFF7A45, 0x05514F, 0x0A1F1F, White, 0xFFD166),
            LeagueColors.Slate => new LeaguePalette(0x4A5568, 0xCBD5E0, 0xE53E3E, 0x1A202C, 0x111318, 0x90CDF4, 0xFBB6CE),
            LeagueColors.Midnight => new LeaguePalette(0x1E2A78, 0x8EA2FF, 0xF7C948, 0x0B1035, 0x05081C, 0x7FDBFF, 0xFF8FA3),
            LeagueColors.Lime => new LeaguePalette(0x7CC423, 0xE3F9B8, 0x2B2B2B, 0x3D6610, 0x17240A, White, 0xFFF36B),
            LeagueColors.Sunset => new LeaguePalette(0xFF6B35, 0xFFD3B6, 0x6A2C91, 0x8C2A05, 0x2A0E05, 0xFFE45E, White),
            LeagueColors.Carbon => new LeaguePalette(0x1E1E1E, 0xD9D9D9, 0xD62828, 0x000000, 0x000000, White, 0xFF6B6B),
            _ => new LeaguePalette(0x2E9BEA, 0xA9DDF7, 0xF24A35, 0x123C8C, 0x17172A, 0x7A6CF2, 0xF27070)
        };

        private static Color Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, byte.MaxValue);
    }
}
