// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player
{
    internal sealed class NameFilter
    {
        internal const string Unnamed = "Player";
        internal const string Replacement = "BADGORILLA";
        internal const int MaxLength = 12;
        private const int CacheLimit = 256;

        private readonly Dictionary<string, string> shown = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Func<string, bool> allowed;

        internal NameFilter(Func<string, bool> allowed) => this.allowed = allowed;

        internal string Show(string? name)
        {
            if (string.IsNullOrEmpty(name) || name == Unnamed) return Unnamed;
            if (shown.TryGetValue(name!, out string? filtered)) return filtered;
            filtered = Filter(name!);
            if (shown.Count >= CacheLimit) shown.Clear();
            shown[name!] = filtered;
            return filtered;
        }

        private string Filter(string name)
        {
            if (!name.All(IsPlain) || !allowed(name)) return Replacement;
            return (name.Length > MaxLength ? name.Substring(0, MaxLength) : name).ToUpperInvariant();
        }

        private static bool IsPlain(char c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
    }
}
