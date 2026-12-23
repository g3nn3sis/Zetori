// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;

namespace Zetori.UI.Desktop.Styling
{
    internal static class DesktopStyles
    {
        internal static readonly string[] Names =
        {
            "Zetori", "Dark", "Light", "High Contrast", "Blue Orange", "Frost", "Liquid Glass", "Neon", "Aurora", "Hologram", "Ember"
        };

        internal const DesktopStyle Default = DesktopStyle.Ember;

        private static readonly Theme reference = new Theme();
        private static DesktopStyle? applied;

        internal static Theme Reference
        {
            get
            {
                DesktopStyle style = CasterConfig.Style.Style.Value;
                if (applied != style)
                {
                    reference.Apply(style);
                    applied = style;
                }
                return reference;
            }
        }

        internal static Theme ThemeOf(DesktopStyle style)
        {
            var theme = new Theme();
            theme.Apply(style);
            return theme;
        }

        internal static void Select(DesktopStyle style)
        {
            CasterConfig.Style.Style.Value = style;
            Theme chosen = Reference;
            CasterConfig.Style.CopyFrom(chosen);
            CasterConfig.PanelGradient.Value = false;
            CasterConfig.PanelOpacity.Value = chosen.Opacity;
            if (style != DesktopStyle.Zetori) CasterConfig.Theme.Value = ColorSpace.StyleName;
            else if (ColorSpace.IsStyle) CasterConfig.Theme.Value = ColorSpace.Themes[0].Name;
        }
    }
}
