// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.InGame
{
    internal static class InGameMetrics
    {
        public const float FaceHalfWidth = 0.217f;
        public const float FaceHalfHeight = 0.167f;
        public const float FaceMargin = FaceHalfWidth - Right;
        public const float FaceDepth = -0.0102f;
        public const float Left = -0.206f;
        public const float Right = 0.206f;
        public const float Top = 0.156f;
        public const float Bottom = -0.156f;

        public const float ExpandedScale = 1.5f;
        public const float SideWidth = 0.25f;
        public const float SideGap = 0.008f;
        public const float RailWidth = 0.094f;
        public const float RailTabHeight = 0.026f;

        public const float ButtonHeight = 0.025f;
        public const float TitleHeight = 0.025f;
        public const float SliderHeight = 0.022f;
        public const float SwatchHeight = 0.02f;
        public const float WheelHeight = 0.09f;
        public const float BrandHeight = 0.034f;
        public const float CardHeight = 0.055f;
        public const float TileHeight = 0.074f;
        public const float HeroHeight = 0.054f;
        public const float ReadingHeight = 0.0165f;
        public const float WaveHeight = 0.044f;
        public const float StatHeight = 0.041f;
        public const float ActionHeight = 0.041f;
        public const float PickerHeight = 0.034f;
        public const float PlayerHeight = 0.046f;
        public const float SmallPlayerHeight = 0.0285f;
        public const float RowGap = 0.0028f;
        public const float ColumnGap = 0.0035f;
        public const float RegionGap = 0.006f;
        public const float ScrollbarWidth = 0.011f;
        public const float ScrollbarGap = 0.005f;
        public const float MinimumThumbHeight = 0.02f;

        public const float QuadDepth = -0.0112f;
        public const float FillDepth = -0.0117f;
        public const float KnobDepth = -0.0122f;
        public const float TextDepth = -0.0128f;
        public const float MenuBorderDepth = -0.0134f;
        public const float MenuDepth = -0.0137f;
        public const float MenuLift = 0.0035f;
        public const float CursorDepth = -0.0176f;

        public const float MenuGap = 0.002f;
        public const float MenuPadding = 0.003f;
        public const float MenuBorder = 0.0012f;
        public const float MenuMinimumWidth = 0.12f;

        public const float KeyboardInset = FaceMargin;
        public const float KeyboardBorder = 0.0018f;
        public const float KeyboardRimDepth = -0.0096f;

        public const float ControlFontSize = 0.12f;
        public const float LabelFontSize = 0.1f;
        public const float TitleFontSize = 0.13f;
        public const float BrandFontSize = 0.22f;
        public const float FigureFontSize = 0.21f;
        public const float CaptionFontSize = 0.085f;
        public const float MinimumFontSize = 0.055f;

        private const float LabelLineHeight = 0.0145f;
        private const float LabelPadding = 0.003f;
        private const float LabelCharacterWidth = 0.0052f;
        private const int MaximumLabelLines = 4;

        public static float BlockHeight(int lines) => lines * LabelLineHeight + LabelPadding;

        public static float LabelHeight(string text, float width)
        {
            int perLine = Mathf.Max(1, Mathf.FloorToInt(width / LabelCharacterWidth));
            int lines = Mathf.Clamp((text.Length + perLine - 1) / perLine, 1, MaximumLabelLines);
            return lines * LabelLineHeight + LabelPadding;
        }
    }
}
