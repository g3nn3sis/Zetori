// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Shared.Assets;
using TMPro;
using UnityEngine;

namespace Zetori.Hud
{
    internal static class HudFonts
    {
        private const string VrPanelFontName = "_Micro5-Regular SDF";

        internal static TMP_FontAsset? CurrentFont => FontAt(CasterConfig.HudFont.Value);

        internal static TMP_FontAsset? VrPanelFont =>
            Array.Find(AssetManager.discoveredFonts, font => font.name == VrPanelFontName) ?? CurrentFont;

        internal static TMP_FontAsset? FontAt(int index)
        {
            TMP_FontAsset[] fonts = AssetManager.discoveredFonts;
            if (fonts.Length == 0) return null;
            return fonts[Mathf.Clamp(index, 0, fonts.Length - 1)];
        }

        internal static void ApplyFont(GameObject root, int index)
        {
            TMP_FontAsset? font = FontAt(index);
            if (font == null) return;
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                text.font = font;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Overflow;
            }
        }
    }
}
