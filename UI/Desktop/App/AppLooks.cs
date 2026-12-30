// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Styling;

namespace Zetori.UI.Desktop.App
{
    internal static class AppLooks
    {
        private const float ControlRounding = 0.55f;
        private const int WindowPadding = 12;
        private const int RowSpacing = 5;
        private const float RippleStrength = 0.35f;
        private const float GlowStrength = 0.45f;
        private const float LeastBright = 0.72f;
        private static readonly Color Steel = new Color32(84, 94, 116, 255);
        private const float AccentRate = 16f;
        private const float GlassShare = 0.45f;
        private static readonly Color DarkText = new Color32(26, 30, 40, 255);
        private static readonly Color LightText = new Color32(236, 239, 245, 255);
        private static readonly Color LightEdge = new Color(1f, 1f, 1f, 0.11f);
        private static readonly Color DarkEdge = new Color(0.1f, 0.13f, 0.22f, 0.16f);

        private static Theme? samples;

        internal static void ApplyTo(Theme theme, AppSettings settings)
        {
            theme.Gradient = theme.Animated = false;
            theme.Ambient = AmbientEffect.None;
            theme.Accent = theme.Secondary = Towards(theme.Accent, Legible(settings), settings.Animations.Value && theme.Gloss);
            theme.Gloss = true;
            theme.Shine = settings.Gloss.Value;
            Paint(theme, settings.Palette.Value);
            theme.Glass = settings.Glass.Value;
            theme.GlassBlur = settings.Glass.Value ? settings.GlassBlur.Value : 0f;
            theme.GlassRefraction = theme.GlassGrain = settings.Glass.Value ? GlassShare * settings.Gloss.Value : 0f;
            theme.GlassDispersion = theme.GlassShine = theme.Spotlight = theme.BorderBeam = theme.SceneBlur = 0f;
            theme.Glow = GlowStrength * settings.Gloss.Value;
            theme.Ripple = RippleStrength;
            theme.SceneDim = settings.Dim.Value;
            theme.Opacity = theme.Bright ? Mathf.Lerp(LeastBright, 1f, Mathf.InverseLerp(AppSettings.LeastOpacity, 1f, settings.Opacity.Value)) : settings.Opacity.Value;
            theme.Border = 1;
            theme.CornerRadius = settings.Corners.Value;
            theme.ControlRadius = Mathf.RoundToInt(settings.Corners.Value * ControlRounding);
            theme.Padding = WindowPadding;
            theme.Spacing = RowSpacing;
            theme.FontSize = settings.TextSize.Value;
            theme.Compact = settings.Compact.Value;
            theme.ReducedMotion = !settings.Animations.Value;
        }

        private static Color Legible(AppSettings settings) => settings.Accent.Value == AppAccent.Silver && settings.Palette.Value == AppPalette.Porcelain
            ? Steel : AccentOf(settings.Accent.Value, settings);

        private static Color Towards(Color now, Color wanted, bool smooth)
        {
            if (!smooth) return wanted;
            Color next = Color.Lerp(now, wanted, Easing.Blend(AccentRate, Mathf.Min(Time.unscaledDeltaTime, 0.05f)));
            float left = Mathf.Abs(next.r - wanted.r) + Mathf.Abs(next.g - wanted.g) + Mathf.Abs(next.b - wanted.b);
            return left < 0.01f ? wanted : next;
        }

        internal static Color SurfaceOf(AppPalette palette)
        {
            samples ??= new Theme();
            Paint(samples, palette);
            return samples.Background;
        }

        internal static Color AccentOf(AppAccent accent, AppSettings settings) => accent switch
        {
            AppAccent.Ember => new Color32(255, 122, 48, 255),
            AppAccent.Gold => new Color32(240, 180, 41, 255),
            AppAccent.Emerald => new Color32(38, 190, 125, 255),
            AppAccent.Sky => new Color32(52, 146, 255, 255),
            AppAccent.Violet => new Color32(139, 98, 255, 255),
            AppAccent.Rose => new Color32(240, 78, 142, 255),
            AppAccent.Silver => new Color32(196, 204, 218, 255),
            AppAccent.Custom => new Color(settings.AccentRed.Value, settings.AccentGreen.Value, settings.AccentBlue.Value),
            _ => new Color32(235, 38, 46, 255)
        };

        private static void Paint(Theme theme, AppPalette palette)
        {
            switch (palette)
            {
                case AppPalette.Midnight:
                    Dark(theme, new Color32(13, 18, 33, 255), new Color32(25, 33, 56, 255), new Color32(44, 56, 90, 255), new Color32(8, 11, 22, 255));
                    break;
                case AppPalette.Obsidian:
                    Dark(theme, new Color32(8, 8, 10, 255), new Color32(20, 20, 24, 255), new Color32(40, 40, 47, 255), new Color32(3, 3, 5, 255));
                    break;
                case AppPalette.Plum:
                    Dark(theme, new Color32(25, 17, 34, 255), new Color32(41, 29, 54, 255), new Color32(66, 48, 86, 255), new Color32(15, 9, 21, 255));
                    break;
                case AppPalette.Pine:
                    Dark(theme, new Color32(13, 25, 23, 255), new Color32(24, 41, 37, 255), new Color32(41, 66, 60, 255), new Color32(7, 15, 14, 255));
                    break;
                case AppPalette.Porcelain:
                    Paint(theme, new Color32(226, 230, 238, 255), new Color32(246, 248, 252, 255), new Color32(224, 229, 239, 255), new Color32(255, 255, 255, 255));
                    theme.Text = DarkText;
                    theme.Edge = DarkEdge;
                    break;
                default:
                    Dark(theme, new Color32(21, 23, 28, 255), new Color32(34, 37, 45, 255), new Color32(56, 60, 72, 255), new Color32(13, 14, 18, 255));
                    break;
            }
        }

        private static void Dark(Theme theme, Color background, Color card, Color button, Color field)
        {
            Paint(theme, background, card, button, field);
            theme.Text = LightText;
            theme.Edge = LightEdge;
        }

        private static void Paint(Theme theme, Color background, Color card, Color button, Color field)
        {
            theme.Background = background;
            theme.Card = card;
            theme.Button = button;
            theme.Field = field;
        }
    }
}
