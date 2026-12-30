// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Styling;

namespace Zetori.UI.Desktop
{
    internal static class DesktopDecoration
    {
        internal static void Background(Rect area, GUIStyle style)
        {
            if (Event.current.type == EventType.Repaint)
                style.Draw(area, GUIContent.none, false, false, false, false);
        }

        internal static void Panel(Rect area, Theme theme, float scale, GUIStyle style)
        {
            if (theme.Gloss) theme.Look(scale).Skin.DrawFrame(area, 0f, 0f);
            else Background(area, style);
        }

        internal static void Shadow(Rect area, Theme theme, float strength = 1f)
        {
            if (Event.current.type != EventType.Repaint || theme.Shadow <= 0f) return;
            const float offset = 3f;
            float opacity = theme.Shadow * strength * (theme.Glass ? 0.36f : 1f);
            area.y += offset;
            for (int spread = 7; spread >= -5; spread -= 3)
            {
                Rect layer = Rect.MinMaxRect(area.xMin - spread, area.yMin - spread, area.xMax + spread, area.yMax + spread);
                float alpha = opacity * (10f - Mathf.Abs(spread)) / 30f;
                Fill(layer, new Color(0f, 0f, 0f, alpha), Mathf.Max(0f, theme.CornerRadius + spread));
            }
        }

        internal static void Dot(float centerX, float centerY, float diameter, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            float radius = diameter * 0.5f;
            Fill(new Rect(centerX - radius, centerY - radius, diameter, diameter), color, radius);
        }

        private static void Fill(Rect area, Color color, float radius) =>
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, GUI.color * color, 0f, radius);
    }
}
