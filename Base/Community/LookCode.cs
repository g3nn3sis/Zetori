// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud;
using Zetori.UI.Gradients;

namespace Zetori.Base.Community
{
    internal sealed class LookCode
    {
        private const string Prefix = "ZetoriLook1";
        internal const int MaximumLength = 128;

        internal string Accent { get; }
        internal HudStyle Scoreboard { get; }
        internal HudStyle Leaderboard { get; }
        internal HudStyle Lava { get; }
        internal HudStyle Feed { get; }
        internal GradientDirection Direction { get; }
        internal bool Animated { get; }
        internal string Stops { get; }

        internal LookCode(string accent, HudStyle scoreboard, HudStyle leaderboard, HudStyle lava, HudStyle feed,
            GradientDirection direction, bool animated, string stops)
        {
            Accent = accent;
            Scoreboard = scoreboard;
            Leaderboard = leaderboard;
            Lava = lava;
            Feed = feed;
            Direction = direction;
            Animated = animated;
            Stops = stops;
        }

        internal string Encode()
        {
            string styles = $"{(int)Scoreboard}{(int)Leaderboard}{(int)Lava}{(int)Feed}";
            string core = $"{Prefix}:{Accent}:{styles}";
            return Stops.Length == 0 ? core : $"{core}:{(int)Direction}{(Animated ? 1 : 0)}:{Stops}";
        }

        internal static LookCode? Parse(string? text)
        {
            if (text == null || text.Length > MaximumLength) return null;
            string[] parts = text.Trim().Split(':');
            if (parts.Length != 3 && parts.Length != 5) return null;
            if (parts[0] != Prefix || !IsRgb(parts[1])) return null;
            string styles = parts[2];
            if (styles.Length != 4 || styles[0] < '0' || styles[0] > '2') return null;
            for (int i = 1; i < styles.Length; i++)
                if (!IsBit(styles[i])) return null;
            GradientDirection direction = GradientDirection.Horizontal;
            bool animated = false;
            string stops = string.Empty;
            if (parts.Length == 5)
            {
                string mode = parts[3];
                if (mode.Length != 2 || mode[0] < '0' || mode[0] > '3' || !IsBit(mode[1])) return null;
                direction = (GradientDirection)(mode[0] - '0');
                animated = mode[1] == '1';
                stops = parts[4];
                string[] colors = stops.Split(',');
                if (colors.Length < 2 || colors.Length > 10 || !colors.All(IsRgb)) return null;
            }
            return new LookCode(parts[1], Style(styles[0]), Style(styles[1]), Style(styles[2]), Style(styles[3]),
                direction, animated, stops);
        }

        private static HudStyle Style(char value) => (HudStyle)(value - '0');

        private static bool IsBit(char value) => value == '0' || value == '1';

        private static bool IsRgb(string value) => value.Length == 6 && value.All(Uri.IsHexDigit);
    }
}
