// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Gradients;

namespace Zetori.Hud.Editing
{
    internal static class HudFrame
    {
        private const float Border = 2f;
        private const float FillAlpha = 0.12f;
        private const float HotFillAlpha = 0.28f;
        private const float NameHeight = 18f;
        private const float NameMinimumWidth = 140f;
        private const int NameFontSize = 12;

        private static GUIStyle? nameStyle;

        internal static void Draw(Rect area, string name, bool hot)
        {
            if (Event.current.type != EventType.Repaint) return;
            Fill(area, area, hot ? HotFillAlpha : FillAlpha);
            Fill(new Rect(area.x, area.y, area.width, Border), area, 1f);
            Fill(new Rect(area.x, area.yMax - Border, area.width, Border), area, 1f);
            Fill(new Rect(area.x, area.y, Border, area.height), area, 1f);
            Fill(new Rect(area.xMax - Border, area.y, Border, area.height), area, 1f);
            float nameY = area.y >= NameHeight ? area.y - NameHeight : area.y + Border;
            GUI.Label(new Rect(area.x + Border * 2f, nameY, Mathf.Max(area.width, NameMinimumWidth), NameHeight), name, NameStyle);
        }

        private static void Fill(Rect target, Rect span, float alpha)
        {
            if (PanelGradient.Active)
            {
                PanelSkin.DrawGradientRect(PanelGradient.Ramp, target, span, alpha);
                return;
            }
            Color previous = PanelSkin.Tint(PanelSkin.WithAlpha(UI.ColorSpace.Current.Color, alpha));
            GUI.DrawTexture(target, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static GUIStyle NameStyle => nameStyle ??= CreateNameStyle();

        private static GUIStyle CreateNameStyle()
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = NameFontSize, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            style.normal.textColor = Color.white;
            return style;
        }
    }
}
