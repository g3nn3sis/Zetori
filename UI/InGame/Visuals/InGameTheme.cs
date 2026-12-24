// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Gradients;

namespace Zetori.UI.InGame.Visuals
{
    internal static class InGameTheme
    {
        public const float ControlRadius = 0.0055f;
        public const float CardRadius = 0.0075f;
        public const float RuleThickness = 0.0008f;
        public const float RuleTint = 0.45f;
        public const float TileStripHeight = 0.0016f;
        public const float TileStripTint = 0.35f;
        public const float DisabledActiveTint = 0.3f;
        private const float LightAccentLuminance = 0.6f;
        private const float MinimumIconLuminance = 0.25f;
        private const float DimIconLift = 0.5f;
        private const string BrandSpacing = "0.08em";
        private const string BrandDetailSize = "45%";
        private const string BrandDetailColor = "8C8F9E";

        public static readonly Color IdleColor = new Color(0.17f, 0.18f, 0.21f);
        public static readonly Color HoverColor = new Color(0.26f, 0.27f, 0.32f);
        public static readonly Color DisabledColor = new Color(0.09f, 0.09f, 0.11f);
        public static readonly Color TextColor = Color.white;
        public static readonly Color DarkTextColor = new Color(0.06f, 0.06f, 0.08f);
        public static readonly Color LabelColor = new Color(0.82f, 0.83f, 0.88f);
        public static readonly Color DisabledTextColor = new Color(0.42f, 0.43f, 0.48f);

        public static Color AccentAt(Vector2 point, Color accent, GradientRamp gradient) => AccentAt(point, accent, gradient, InGameFrame.Normal);

        public static Color AccentAt(Vector2 point, Color accent, GradientRamp gradient, InGameFrame frame)
        {
            if (!gradient.Active) return accent;
            float u = Mathf.InverseLerp(frame.Left, frame.Right, point.x);
            float v = Mathf.InverseLerp(frame.Top, frame.Bottom, point.y);
            return gradient.Sample(gradient.Position(u, v));
        }

        public static Color TextOn(Color background) => Luminance(background) > LightAccentLuminance ? DarkTextColor : TextColor;

        public static Color LiftedIcon(Color color) => Luminance(color) < MinimumIconLuminance ? Color.Lerp(color, Color.white, DimIconLift) : color;

        public static string BrandMarkup(string name, string detail) =>
            $"<cspace={BrandSpacing}>{name}</cspace> <size={BrandDetailSize}><color=#{BrandDetailColor}>{detail}</color></size>";

        private static float Luminance(Color color) => 0.2126f * color.r + 0.7152f * color.g + 0.0722f * color.b;
    }
}
