// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Menus
{
    internal sealed class MenuStyles
    {
        private const int RegularSize = 11;
        private const int TitleSize = 12;
        private const int SmallSize = 9;

        private GUIStyle? regular, centered, right, title, small;

        internal GUIStyle Regular => regular ??= Create(RegularSize, FontStyle.Normal, TextAnchor.MiddleLeft);

        internal GUIStyle Centered => centered ??= Create(RegularSize, FontStyle.Normal, TextAnchor.MiddleCenter);

        internal GUIStyle Right => right ??= Create(RegularSize, FontStyle.Normal, TextAnchor.MiddleRight);

        internal GUIStyle Title => title ??= Create(TitleSize, FontStyle.Bold, TextAnchor.MiddleLeft);

        internal GUIStyle Small => small ??= Create(SmallSize, FontStyle.Normal, TextAnchor.MiddleLeft);

        internal void Label(Rect area, string text, GUIStyle style, float alpha = 1f)
        {
            Color previous = GUI.color;
            GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * alpha);
            GUI.Label(area, text, style);
            GUI.color = previous;
        }

        private static GUIStyle Create(int size, FontStyle fontStyle, TextAnchor alignment)
        {
            var none = new RectOffset(0, 0, 0, 0);
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = fontStyle, alignment = alignment, padding = none, margin = none, wordWrap = false, clipping = TextClipping.Clip };
            style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = Color.white;
            style.onNormal.textColor = style.onHover.textColor = style.onActive.textColor = style.onFocused.textColor = Color.white;
            return style;
        }
    }
}
