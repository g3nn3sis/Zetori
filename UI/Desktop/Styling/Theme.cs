// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.Styling
{
    internal sealed class Theme : IDisposable
    {
        internal const float Shadow = 0.5f;
        private const float FrameAlpha = 0.9f;
        private const float LeastPresence = 0.2f, LeastAccentPresence = 0.55f;
        private const int MostLooks = 4;
        private readonly ThemeSkin skin = new();
        private readonly List<WindowAppearance> looks = new();
        private Color accent, background, card, button, fieldColor, text = Color.white, edge;
        private bool compact, glass, reducedMotion;
        private int fontSize = 13, cornerRadius = 12, controlRadius = 7, padding = 12, spacing = 5, border = 1;
        private float opacity = 1, shine, glassBlur, glassRefraction, glassGrain, glow, ripple, sceneDim;
        private int toneChanges;

        internal int Revision { get; private set; }

        internal int SkinRevision => Revision - toneChanges;

        internal Color Accent
        {
            get => accent;
            set => Tone(ref accent, value);
        }

        internal float Opacity
        {
            get => opacity;
            set => Tone(ref opacity, Mathf.Clamp(value, 0.1f, 1));
        }

        internal float Shine
        {
            get => shine;
            set => Tone(ref shine, Mathf.Clamp01(value));
        }

        internal float GlassBlur
        {
            get => glassBlur;
            set => Tone(ref glassBlur, Mathf.Clamp(value, 0, 40));
        }

        internal float GlassRefraction
        {
            get => glassRefraction;
            set => Tone(ref glassRefraction, Mathf.Clamp01(value));
        }

        internal float GlassGrain
        {
            get => glassGrain;
            set => Tone(ref glassGrain, Mathf.Clamp01(value));
        }

        internal float Glow
        {
            get => glow;
            set => Tone(ref glow, Mathf.Clamp01(value));
        }

        internal float Ripple
        {
            get => ripple;
            set => Tone(ref ripple, Mathf.Clamp01(value));
        }

        internal float SceneDim
        {
            get => sceneDim;
            set => Tone(ref sceneDim, Mathf.Clamp01(value));
        }

        internal Color Background
        {
            get => background;
            set => Set(ref background, value);
        }

        internal Color Card
        {
            get => card;
            set => Set(ref card, value);
        }

        internal Color Button
        {
            get => button;
            set => Set(ref button, value);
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

        internal Color Edge
        {
            get => edge;
            set => Set(ref edge, value);
        }

        internal bool Compact
        {
            get => compact;
            set => Set(ref compact, value);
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

        internal GUISkin Skin => skin.Resolve(this);

        internal Color FrameColor => WindowSkin.WithAlpha(Background, FrameAlpha);

        internal float Presence => Mathf.Lerp(LeastPresence, 1, Opacity);

        internal float AccentPresence => Mathf.Lerp(LeastAccentPresence, 1, Opacity);

        internal bool Bright => Text.grayscale < 0.5f;

        internal WindowAppearance Look(float scale)
        {
            WindowAppearance look = FindLook(scale);
            look.Ensure(this, scale);
            return look;
        }

        private WindowAppearance FindLook(float scale)
        {
            int at = looks.FindIndex(look => look.Scale == scale);
            if (at < 0 && looks.Count == MostLooks) at = 0;
            WindowAppearance found = at < 0 ? new WindowAppearance() : looks[at];
            if (at >= 0 && at == looks.Count - 1) return found;
            if (at >= 0) looks.RemoveAt(at);
            looks.Add(found);
            return found;
        }

        internal void Match(Theme other)
        {
            Accent = other.Accent;
            Opacity = other.Opacity;
            Shine = other.Shine;
            GlassBlur = other.GlassBlur;
            GlassRefraction = other.GlassRefraction;
            GlassGrain = other.GlassGrain;
            Glow = other.Glow;
            Ripple = other.Ripple;
            SceneDim = other.SceneDim;
            Background = other.Background;
            Card = other.Card;
            Button = other.Button;
            Field = other.Field;
            Text = other.Text;
            Edge = other.Edge;
            Compact = other.Compact;
            Glass = other.Glass;
            ReducedMotion = other.ReducedMotion;
            FontSize = other.FontSize;
            CornerRadius = other.CornerRadius;
            ControlRadius = other.ControlRadius;
            Padding = other.Padding;
            Spacing = other.Spacing;
            Border = other.Border;
        }

        private void Tone<T>(ref T slot, T next)
        {
            int before = Revision;
            Set(ref slot, next);
            toneChanges += Revision - before;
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
            foreach (WindowAppearance look in looks) look.Dispose();
            looks.Clear();
        }
    }
}
