// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Gradients;

namespace Zetori.UI.InGame.Visuals
{
    internal static class InGameTheme
    {
        internal const float RuleThickness = 0.0008f;
        internal const float RuleTint = 0.45f;
        internal const float TileStripHeight = 0.0016f;
        internal const float TileStripTint = 0.35f;
        internal const float DisabledActiveTint = 0.3f;
        private const float LightAccentLuminance = 0.6f;
        private const float MinimumIconLuminance = 0.25f;
        private const float DimIconLift = 0.5f;
        private const string BrandSpacing = "0.08em";
        private const string BrandDetailSize = "45%";
        private const string BrandDetailColor = "8C8F9E";

        internal static readonly Color IdleColor = new Color(0.17f, 0.18f, 0.21f);
        internal static readonly Color HoverColor = new Color(0.26f, 0.27f, 0.32f);
        internal static readonly Color DisabledColor = new Color(0.09f, 0.09f, 0.11f);
        internal static readonly Color TextColor = Color.white;
        internal static readonly Color DarkTextColor = new Color(0.06f, 0.06f, 0.08f);
        internal static readonly Color LabelColor = new Color(0.82f, 0.83f, 0.88f);
        internal static readonly Color DisabledTextColor = new Color(0.42f, 0.43f, 0.48f);

        internal static Color AccentAt(Vector2 point, Color accent) => AccentAt(point, accent, InGameFrame.Normal);

        internal static Color AccentAt(Vector2 point, Color accent, InGameFrame frame)
        {
            if (!PanelGradient.Active) return accent;
            float u = Mathf.InverseLerp(frame.Left, frame.Right, point.x);
            float v = Mathf.InverseLerp(frame.Top, frame.Bottom, point.y);
            return PanelGradient.Sample(PanelGradient.Position(u, v));
        }

        internal static Color TextOn(Color background) => Luminance(background) > LightAccentLuminance ? DarkTextColor : TextColor;

        internal static Color LiftedIcon(Color color) => Luminance(color) < MinimumIconLuminance ? Color.Lerp(color, Color.white, DimIconLift) : color;

        internal static string BrandMarkup(string name, string detail) =>
            $"<cspace={BrandSpacing}>{name}</cspace> <size={BrandDetailSize}><color=#{BrandDetailColor}>{detail}</color></size>";

        private static float Luminance(Color color) => 0.2126f * color.r + 0.7152f * color.g + 0.0722f * color.b;
    }
}
