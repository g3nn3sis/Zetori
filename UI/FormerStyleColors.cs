// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;

namespace Zetori.UI
{
    internal static class FormerStyleColors
    {
        private const string Saved = "Style Colors";
        private static readonly (string Section, string Key) Theme = ("Interface", "Theme Name");
        private static readonly (string Section, string Key) Style = ("Panel Style", "Style");

        internal static string Renew(string settings)
        {
            Dictionary<(string Section, string Key), string> stored = ConfigFormat.StoredValues(settings);
            if (!stored.TryGetValue(Theme, out string? theme) || theme != Saved) return settings;
            stored.TryGetValue(Style, out string? style);
            return ConfigFormat.ReplaceValue(settings, new HashSet<(string Section, string Key)> { Theme }, Saved, ColorOf(style));
        }

        private static string ColorOf(string? style) => style switch
        {
            "Zetori" => "Red",
            "Dark" => "Violet",
            "Light" => "Cobalt",
            "HighContrast" => "Canary",
            "BlueOrange" => "Azure",
            "LiquidGlass" => "Ice",
            "Frost" or "Neon" or "Aurora" or "Hologram" => style,
            _ => "Ember"
        };
    }
}
