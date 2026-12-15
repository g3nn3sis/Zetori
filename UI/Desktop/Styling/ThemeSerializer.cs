// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Xml.Linq;
using UnityEngine;

namespace Zetori.UI.Desktop.Styling
{
    internal static class ThemeSerializer
    {
        internal static void Save(Theme theme, string path)
        {
            ThemeFile.Save(path,
                new XAttribute(nameof(Theme.Accent), Encode(theme.Accent)),
                new XAttribute(nameof(Theme.Secondary), Encode(theme.Secondary)),
                new XAttribute(nameof(Theme.Background), Encode(theme.Background)),
                new XAttribute(nameof(Theme.Button), Encode(theme.Button)),
                new XAttribute(nameof(Theme.Field), Encode(theme.Field)),
                new XAttribute(nameof(Theme.Text), Encode(theme.Text)),
                new XAttribute(nameof(Theme.Compact), theme.Compact),
                new XAttribute(nameof(Theme.Glass), theme.Glass),
                new XAttribute(nameof(Theme.Gradient), theme.Gradient),
                new XAttribute(nameof(Theme.Animated), theme.Animated),
                new XAttribute(nameof(Theme.CornerRadius), theme.CornerRadius),
                new XAttribute(nameof(Theme.ControlRadius), theme.ControlRadius),
                new XAttribute(nameof(Theme.FontSize), theme.FontSize),
                new XAttribute(nameof(Theme.AnimationSpeed), theme.AnimationSpeed),
                new XAttribute(nameof(Theme.Opacity), theme.Opacity),
                new XAttribute(nameof(Theme.FontName), theme.FontName));
        }

        internal static Theme Read(string path)
        {
            var file = ThemeFile.Read(path);

            Color32 Color(string key)
            {
                var (red, green, blue, alpha) = file.Color(key);
                return new Color32(red, green, blue, alpha);
            }

            return new Theme
            {
                Accent = Color(nameof(Theme.Accent)),
                Secondary = Color(nameof(Theme.Secondary)),
                Background = Color(nameof(Theme.Background)),
                Button = Color(nameof(Theme.Button)),
                Field = Color(nameof(Theme.Field)),
                Text = Color(nameof(Theme.Text)),
                Compact = (bool)file[nameof(Theme.Compact)],
                Glass = (bool)file[nameof(Theme.Glass)],
                Gradient = (bool)file[nameof(Theme.Gradient)],
                Animated = (bool)file[nameof(Theme.Animated)],
                CornerRadius = (int)file[nameof(Theme.CornerRadius)],
                ControlRadius = (int)file[nameof(Theme.ControlRadius)],
                FontSize = (int)file[nameof(Theme.FontSize)],
                AnimationSpeed = (float)file[nameof(Theme.AnimationSpeed)],
                Opacity = (float)file[nameof(Theme.Opacity)],
                FontName = file[nameof(Theme.FontName)].Value
            };
        }

        private static string Encode(Color32 color) => $"{color.r:X2}{color.g:X2}{color.b:X2}{color.a:X2}";
    }
}
