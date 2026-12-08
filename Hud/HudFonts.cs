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
        internal static TMP_FontAsset? CurrentFont
        {
            get
            {
                TMP_FontAsset[] fonts = AssetManager.discoveredFonts;
                if (fonts.Length == 0) return null;
                return fonts[Mathf.Clamp(CasterConfig.HudFont.Value, 0, fonts.Length - 1)];
            }
        }

        internal static void ApplyFont(GameObject root)
        {
            TMP_FontAsset? font = CurrentFont;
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
