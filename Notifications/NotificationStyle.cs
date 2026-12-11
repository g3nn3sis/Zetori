// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.Shared.Assets;

namespace Zetori.Notifications
{
    internal static class NotificationStyle
    {
        private const int TextureSize = 48;
        private const int SliceBorder = 16;
        private const float PixelsPerUnit = 2400f;
        private const float BackgroundOpacity = 0.85f;
        private const float BackdropPaddingX = 0.012f;
        private const float BackdropPaddingY = 0.006f;
        private const float BackdropGap = 0.004f;

        private static Sprite? roundedSprite;
        private static Sprite? squareSprite;

        internal static bool HasBackground => CasterConfig.NotificationBackground.Value;

        internal static Color BackgroundColor
        {
            get
            {
                Color color = CasterConfig.NotificationTheme.Value == NotificationTheme.Custom ? CustomColor : (Color)UI.ColorSpace.Current.Color;
                color.a = BackgroundOpacity;
                return color;
            }
        }

        internal static Color CustomColor => new Color(CasterConfig.NotificationRed.Value, CasterConfig.NotificationGreen.Value, CasterConfig.NotificationBlue.Value);

        internal static Color TextColor => new Color(CasterConfig.NotificationTextRed.Value, CasterConfig.NotificationTextGreen.Value, CasterConfig.NotificationTextBlue.Value);

        internal static TMP_FontAsset? Font
        {
            get
            {
                TMP_FontAsset[] fonts = AssetManager.discoveredFonts;
                if (fonts.Length == 0) return null;
                return fonts[Mathf.Clamp(CasterConfig.NotificationFont.Value, 0, fonts.Length - 1)];
            }
        }

        internal static Sprite BackgroundSprite
        {
            get
            {
                if (CasterConfig.NotificationRoundedCorners.Value)
                {
                    if (roundedSprite == null) roundedSprite = CreateSprite(SliceBorder);
                    return roundedSprite;
                }
                if (squareSprite == null) squareSprite = CreateSprite(0);
                return squareSprite;
            }
        }

        internal static void FrameBackdrop(SpriteRenderer backdrop, TextMeshPro row, float opacity, float rowPitch)
        {
            Sprite sprite = BackgroundSprite;
            if (backdrop.sprite != sprite) backdrop.sprite = sprite;
            var size = new Vector2(row.preferredWidth + BackdropPaddingX * 2f, Mathf.Min(row.preferredHeight + BackdropPaddingY * 2f, rowPitch - BackdropGap));
            if (backdrop.size != size) backdrop.size = size;
            Color color = BackgroundColor;
            color.a *= opacity;
            if (backdrop.color != color) backdrop.color = color;
        }

        private static Sprite CreateSprite(int cornerRadius) => RoundedSprite.Create(TextureSize, cornerRadius, SliceBorder, PixelsPerUnit);
    }
}
