// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.UI.Gradients;
using UnityEngine;

namespace Zetori.UI
{
    internal static class SavedColors
    {
        internal const int Maximum = 12;
        private const char Separator = ',';
        private const string HexPrefix = "#";

        private static readonly List<string> hex = new List<string>();
        private static readonly List<Color> colors = new List<Color>();
        private static string? parsedFrom;

        internal static int Count
        {
            get
            {
                Refresh();
                return hex.Count;
            }
        }

        internal static bool CanSaveCurrent
        {
            get
            {
                Refresh();
                return hex.Count < Maximum && !hex.Contains(CurrentHex());
            }
        }

        internal static Color ColorAt(int index)
        {
            Refresh();
            return colors[index];
        }

        internal static string Label(int index)
        {
            Refresh();
            return HexPrefix + hex[index];
        }

        internal static void SaveCurrent()
        {
            if (!CanSaveCurrent) return;
            var updated = new List<string>(hex) { CurrentHex() };
            Write(updated);
        }

        internal static void Delete(int index)
        {
            Refresh();
            if (index < 0 || index >= hex.Count) return;
            var updated = new List<string>(hex);
            updated.RemoveAt(index);
            Write(updated);
        }

        internal static void Apply(int index)
        {
            Refresh();
            if (index < 0 || index >= colors.Count) return;
            Color color = colors[index];
            CasterConfig.CustomThemeRed.Value = color.r;
            CasterConfig.CustomThemeGreen.Value = color.g;
            CasterConfig.CustomThemeBlue.Value = color.b;
        }

        private static string CurrentHex() => ColorUtility.ToHtmlStringRGB(new Color(CasterConfig.CustomThemeRed.Value, CasterConfig.CustomThemeGreen.Value, CasterConfig.CustomThemeBlue.Value));

        private static void Write(List<string> updated) => CasterConfig.SavedCustomColors.Value = string.Join(Separator.ToString(), updated);

        private static void Refresh()
        {
            string saved = CasterConfig.SavedCustomColors.Value;
            if (ReferenceEquals(saved, parsedFrom)) return;
            parsedFrom = saved;
            hex.Clear();
            colors.Clear();
            foreach (string part in saved.Split(Separator))
            {
                if (hex.Count == Maximum) break;
                if (!PanelGradient.TryParseHex(part, out Color color)) continue;
                hex.Add(ColorUtility.ToHtmlStringRGB(color));
                colors.Add(color);
            }
        }
    }
}
