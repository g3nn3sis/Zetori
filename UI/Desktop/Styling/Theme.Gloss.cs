// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Styling
{
    internal sealed partial class Theme
    {
        private const int DefaultFontSize = 11, DefaultCornerRadius = 12, DefaultControlRadius = 5;
        private const int DefaultPadding = 8, DefaultSpacing = 2, DefaultBorder = 2;
        private const float LeastPresence = 0.2f, LeastAccentPresence = 0.55f;
        private bool gloss;
        private float shine;
        private Color card, edge;

        internal bool Gloss
        {
            get => gloss;
            set => Set(ref gloss, value);
        }

        internal float Shine
        {
            get => shine;
            set => Tone(ref shine, Mathf.Clamp01(value));
        }

        internal Color Card
        {
            get => card;
            set => Set(ref card, value);
        }

        internal Color Edge
        {
            get => edge;
            set => Set(ref edge, value);
        }

        internal Color Outline => Gloss ? Edge : Accent;

        internal float Presence => Mathf.Lerp(LeastPresence, 1, Opacity);

        internal float AccentPresence => Mathf.Lerp(LeastAccentPresence, 1, Opacity);

        internal bool Bright => Text.grayscale < 0.5f;

        internal void DropGloss()
        {
            if (!Gloss) return;
            Gloss = ReducedMotion = false;
            FontSize = DefaultFontSize;
            CornerRadius = DefaultCornerRadius;
            ControlRadius = DefaultControlRadius;
            Padding = DefaultPadding;
            Spacing = DefaultSpacing;
            Border = DefaultBorder;
        }

        internal void Match(Theme other)
        {
            Gloss = other.Gloss;
            Shine = other.Shine;
            Card = other.Card;
            Edge = other.Edge;
            Accent = other.Accent;
            Secondary = other.Secondary;
            Background = other.Background;
            Button = other.Button;
            Field = other.Field;
            Text = other.Text;
            Gradient = other.Gradient;
            Animated = other.Animated;
            Compact = other.Compact;
            Opacity = other.Opacity;
            FontSize = other.FontSize;
            CornerRadius = other.CornerRadius;
            ControlRadius = other.ControlRadius;
            Padding = other.Padding;
            Spacing = other.Spacing;
            Border = other.Border;
            Shadow = other.Shadow;
            AnimationSpeed = other.AnimationSpeed;
            ReducedMotion = other.ReducedMotion;
            Glass = other.Glass;
            GlassBlur = other.GlassBlur;
            GlassRefraction = other.GlassRefraction;
            GlassDispersion = other.GlassDispersion;
            GlassShine = other.GlassShine;
            GlassGrain = other.GlassGrain;
            Glow = other.Glow;
            Spotlight = other.Spotlight;
            BorderBeam = other.BorderBeam;
            Ripple = other.Ripple;
            Ambient = other.Ambient;
            AmbientStrength = other.AmbientStrength;
            SceneBlur = other.SceneBlur;
            SceneDim = other.SceneDim;
        }
    }
}
