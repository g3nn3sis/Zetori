// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.Styling
{
    internal sealed partial class Theme : IDisposable
    {
        private const float DesktopOpacity = 0.63f;
        private const float GlassPanelAlpha = 0.68f;
        private const float GlossPanelAlpha = 0.9f;
        private const float CycleSpeed = 0.18f;
        private const float TurnTolerance = 0.0001f;
        private static readonly Color DesktopButton = new Color32(20, 5, 8, 190);
        private static readonly Color DesktopBackground = new Color32(10, 10, 10, 255);
        private static readonly Color DesktopField = new Color32(20, 20, 20, 230);
        private static readonly Color DefaultSecondary = new Color32(56, 197, 248, 255);
        private readonly ThemeSkin skin = new();
        private const int MostLooks = 4;
        private readonly List<PanelAppearance> looks = new();
        private Color accent = Color.red, secondary = DefaultSecondary;
        private Color button = DesktopButton, background = DesktopBackground, fieldColor = DesktopField, text = Color.white;
        private bool compact, animated, gradient, glass, reducedMotion;
        private int fontSize = DefaultFontSize, cornerRadius = DefaultCornerRadius, controlRadius = DefaultControlRadius;
        private int padding = DefaultPadding, spacing = DefaultSpacing, border = DefaultBorder;
        private float shadow = 0.5f, animationSpeed = 1, opacity = DesktopOpacity;

        internal int Revision { get; private set; }

        internal Color Accent
        {
            get => accent;
            set => Tone(ref accent, value);
        }

        internal Color Secondary
        {
            get => secondary;
            set => Tone(ref secondary, value);
        }

        internal Color Button
        {
            get => button;
            set => Set(ref button, value);
        }

        internal Color Background
        {
            get => background;
            set => Set(ref background, value);
        }

        internal Color Field
        {
            get => fieldColor;
            set => Set(ref fieldColor, value);
        }

        internal Color Text
        {
            get => text;
            set => Set(ref text, value);
        }

        internal bool Compact
        {
            get => compact;
            set => Set(ref compact, value);
        }

        internal bool Animated
        {
            get => animated;
            set => Set(ref animated, value);
        }

        internal bool Gradient
        {
            get => gradient;
            set => Set(ref gradient, value);
        }

        internal bool Glass
        {
            get => glass;
            set => Set(ref glass, value);
        }

        internal bool ReducedMotion
        {
            get => reducedMotion;
            set => Set(ref reducedMotion, value);
        }

        internal int FontSize
        {
            get => fontSize;
            set => Set(ref fontSize, Mathf.Clamp(value, 9, 32));
        }

        internal int CornerRadius
        {
            get => cornerRadius;
            set => Set(ref cornerRadius, Mathf.Clamp(value, 0, 24));
        }

        internal int ControlRadius
        {
            get => controlRadius;
            set => Set(ref controlRadius, Mathf.Clamp(value, 0, 12));
        }

        internal int Padding
        {
            get => padding;
            set => Set(ref padding, Mathf.Clamp(value, 0, 24));
        }

        internal int Spacing
        {
            get => spacing;
            set => Set(ref spacing, Mathf.Clamp(value, 0, 16));
        }

        internal int Border
        {
            get => border;
            set => Set(ref border, Mathf.Clamp(value, 1, 6));
        }

        internal float Shadow
        {
            get => shadow;
            set => Set(ref shadow, Mathf.Clamp01(value));
        }

        internal float AnimationSpeed
        {
            get => animationSpeed;
            set => Set(ref animationSpeed, Mathf.Clamp(value, 0.1f, 4));
        }

        internal float Opacity
        {
            get => opacity;
            set => Tone(ref opacity, Mathf.Clamp(value, 0.1f, 1));
        }

        internal GUISkin Skin => skin.Resolve(this);

        internal Color PanelColor => Gloss ? PanelSkin.WithAlpha(Background, GlossPanelAlpha) : PanelSkin.WithAlpha(Background, Background.a * Opacity * (Glass ? GlassPanelAlpha : 1));

        internal bool Cycles => Animated && !ReducedMotion;

        internal float Phase => Cycles ? (Time.unscaledTime * AnimationSpeed * CycleSpeed) % 1 : 0;

        internal Color Sample(float t)
        {
            if (!Gradient) return Accent;
            return Color.Lerp(Accent, Secondary, Cycles ? Mathf.PingPong(2 * t + Phase * 2, 1) : Mathf.Clamp01(t));
        }

        internal float NextTurn(float t)
        {
            if (!Cycles) return float.PositiveInfinity;
            float turns = 2 * (t + Phase);
            float next = Mathf.Floor(turns) + 1;
            if (next - turns < TurnTolerance) next++;
            return next / 2 - Phase;
        }

        internal PanelAppearance Look(float scale)
        {
            PanelAppearance look = FindLook(scale);
            look.Ensure(this, scale);
            return look;
        }

        private PanelAppearance FindLook(float scale)
        {
            int at = looks.FindIndex(look => look.Scale == scale);
            if (at < 0 && looks.Count == MostLooks) at = 0;
            PanelAppearance found = at < 0 ? new PanelAppearance() : looks[at];
            if (at >= 0 && at == looks.Count - 1) return found;
            if (at >= 0) looks.RemoveAt(at);
            looks.Add(found);
            return found;
        }

        internal void DrawGradient(Rect area, float from = 0, float to = 1)
        {
            if (Event.current.type == EventType.Repaint) skin.Stripe(this, area, from, to);
        }

        internal void Apply(DesktopStyle style)
        {
            Gradient = Animated = Glass = false;
            ResetEffects();
            switch (style)
            {
                case DesktopStyle.Dark:
                    Paint(new Color32(145, 90, 255, 255), DefaultSecondary, new Color32(16, 17, 23, 255),
                        new Color32(32, 33, 42, 255), new Color32(20, 20, 24, 255), 0.95f);
                    break;
                case DesktopStyle.Light:
                    Paint(new Color32(42, 65, 174, 255), DefaultSecondary, new Color32(244, 245, 250, 255),
                        new Color32(218, 226, 246, 255), Color.white, 1);
                    Text = new Color32(19, 25, 47, 255);
                    break;
                case DesktopStyle.HighContrast:
                    Paint(new Color32(255, 221, 0, 255), DefaultSecondary, Color.black, Color.black, new Color32(20, 20, 24, 255), 1);
                    break;
                case DesktopStyle.BlueOrange:
                    Paint(new Color32(86, 180, 233, 255), new Color32(230, 159, 0, 255), new Color32(16, 17, 23, 255),
                        new Color32(32, 33, 42, 255), new Color32(20, 20, 24, 255), 0.95f);
                    break;
                case DesktopStyle.Frost:
                case DesktopStyle.LiquidGlass:
                case DesktopStyle.Neon:
                case DesktopStyle.Aurora:
                case DesktopStyle.Hologram:
                case DesktopStyle.Ember:
                    ApplyEffectStyle(style);
                    break;
                default:
                    Paint(Color.red, DefaultSecondary, DesktopBackground, DesktopButton, DesktopField, DesktopOpacity);
                    break;
            }
        }

        private void Paint(Color accent, Color secondary, Color background, Color button, Color field, float opacity)
        {
            Accent = accent;
            Secondary = secondary;
            Background = background;
            Button = button;
            Field = field;
            Text = Color.white;
            Opacity = opacity;
        }

        private void Tone<T>(ref T slot, T next)
        {
            if (Gloss) SetEffect(ref slot, next);
            else Set(ref slot, next);
        }

        private void Set<T>(ref T slot, T next)
        {
            if (EqualityComparer<T>.Default.Equals(slot, next)) return;
            slot = next;
            Revision++;
        }

        public void Dispose()
        {
            skin.Dispose();
            foreach (PanelAppearance look in looks) look.Dispose();
            looks.Clear();
        }
    }
}
