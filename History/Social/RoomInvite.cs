// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.History.Social
{
    internal static class RoomInvite
    {
        private const string Prefix = "Gorilla Tag room: ";

        internal static string Create(string code) => Prefix + code;

        internal static string? Read(string? text, int maximum)
        {
            if (text == null || text.Length > Prefix.Length + maximum + 4) return null;
            string code = text.Trim();
            if (code.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) code = code.Substring(Prefix.Length);
            if (code.Length == 0 || code.Length > maximum) return null;
            foreach (char c in code)
                if (!(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9')) return null;
            return code.ToUpperInvariant();
        }
    }
}
