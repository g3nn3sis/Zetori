// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player
{
    internal static class Platform
    {
        internal const int Unknown = 0;
        internal const int Meta = 1;
        internal const int Steam = 2;

        internal const string SteamCosmetic = "S. FIRST LOGIN";

        internal static string Name(int platform) => platform switch
        {
            Steam => "Steam",
            Meta => "Meta",
            _ => string.Empty
        };

        internal static int FromProperty(string? value)
        {
            switch ((value ?? string.Empty).ToLowerInvariant())
            {
                case "steam":
                case "pc": return Steam;
                case "meta":
                case "quest":
                case "oculus": return Meta;
                default: return Unknown;
            }
        }

        internal static int FromOwnedCosmetics(ICollection<string>? owned)
        {
            if (owned == null || owned.Count == 0) return Unknown;
            return owned.Contains(SteamCosmetic) ? Steam : Meta;
        }
    }
}
