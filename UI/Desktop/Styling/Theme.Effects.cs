// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Styling
{
    internal sealed partial class Theme
    {
        private const float DefaultGlassBlur = 14, DefaultGlassRefraction = 0.35f, DefaultGlassShine = 0.5f, DefaultGlassGrain = 0.25f;
        private const float DefaultAmbientStrength = 0.5f;
        private float glassBlur = DefaultGlassBlur, glassRefraction = DefaultGlassRefraction, glassDispersion;
        private float glassShine = DefaultGlassShine, glassGrain = DefaultGlassGrain;
        private float glow, spotlight, borderBeam, ripple, sceneBlur, sceneDim;
        private float ambientStrength = DefaultAmbientStrength;
        private AmbientEffect ambient;
        private int effectChanges;

        internal float GlassBlur
        {
            get => glassBlur;
            set => SetEffect(ref glassBlur, Mathf.Clamp(value, 0, 40));
        }

        internal float GlassRefraction
        {
            get => glassRefraction;
            set => SetEffect(ref glassRefraction, Mathf.Clamp01(value));
        }

        internal float GlassDispersion
        {
            get => glassDispersion;
            set => SetEffect(ref glassDispersion, Mathf.Clamp01(value));
        }

        internal float GlassShine
        {
            get => glassShine;
            set => SetEffect(ref glassShine, Mathf.Clamp01(value));
        }

        internal float GlassGrain
        {
            get => glassGrain;
            set => SetEffect(ref glassGrain, Mathf.Clamp01(value));
        }

        internal float Glow
        {
            get => glow;
            set => SetEffect(ref glow, Mathf.Clamp01(value));
        }

        internal float Spotlight
        {
            get => spotlight;
            set => SetEffect(ref spotlight, Mathf.Clamp01(value));
        }

        internal float BorderBeam
        {
            get => borderBeam;
            set => SetEffect(ref borderBeam, Mathf.Clamp01(value));
        }

        internal float Ripple
        {
            get => ripple;
            set => SetEffect(ref ripple, Mathf.Clamp01(value));
        }

        internal AmbientEffect Ambient
        {
            get => ambient;
            set => SetEffect(ref ambient, value);
        }

        internal float AmbientStrength
        {
            get => ambientStrength;
            set => SetEffect(ref ambientStrength, Mathf.Clamp01(value));
        }

        internal float SceneBlur
        {
            get => sceneBlur;
            set => SetEffect(ref sceneBlur, Mathf.Clamp01(value));
        }

        internal float SceneDim
        {
            get => sceneDim;
            set => SetEffect(ref sceneDim, Mathf.Clamp01(value));
        }

        internal int SkinRevision => Revision - effectChanges;

        internal bool Frosted => Gloss || Glass && GlassBlur > 0;

        internal float Clock => ReducedMotion ? 0 : Time.unscaledTime * AnimationSpeed;

        private void SetEffect<T>(ref T slot, T next)
        {
            int before = Revision;
            Set(ref slot, next);
            effectChanges += Revision - before;
        }

        private void ResetEffects()
        {
            GlassBlur = DefaultGlassBlur;
            GlassRefraction = DefaultGlassRefraction;
            GlassShine = DefaultGlassShine;
            GlassGrain = DefaultGlassGrain;
            GlassDispersion = Glow = Spotlight = BorderBeam = Ripple = SceneBlur = SceneDim = 0;
            Ambient = AmbientEffect.None;
            AmbientStrength = DefaultAmbientStrength;
        }

        private void ApplyEffectStyle(DesktopStyle style)
        {
            switch (style)
            {
                case DesktopStyle.Frost:
                    Paint(new Color32(150, 200, 255, 255), new Color32(196, 170, 255, 255), new Color32(18, 23, 36, 255),
                        new Color32(255, 255, 255, 30), new Color32(6, 10, 20, 96), 0.72f);
                    Glass = true;
                    GlassBlur = 20;
                    GlassShine = 0.6f;
                    Spotlight = 0.35f;
                    Ripple = 0.5f;
                    break;
                case DesktopStyle.LiquidGlass:
                    Paint(new Color32(226, 240, 255, 255), new Color32(140, 200, 255, 255), new Color32(20, 26, 38, 255),
                        new Color32(255, 255, 255, 34), new Color32(10, 14, 24, 84), 0.5f);
                    Glass = true;
                    GlassBlur = 7;
                    GlassRefraction = GlassShine = 1;
                    GlassDispersion = 0.6f;
                    GlassGrain = 0;
                    Spotlight = 0.6f;
                    Ripple = 0.7f;
                    break;
                case DesktopStyle.Neon:
                    Paint(new Color32(255, 45, 149, 255), new Color32(0, 229, 255, 255), new Color32(9, 6, 22, 255),
                        new Color32(30, 13, 54, 225), new Color32(15, 9, 34, 235), 0.94f);
                    Gradient = Animated = true;
                    Glow = 0.85f;
                    BorderBeam = 0.8f;
                    Spotlight = 0.4f;
                    Ripple = 0.8f;
                    break;
                case DesktopStyle.Aurora:
                    Paint(new Color32(94, 234, 212, 255), new Color32(167, 139, 250, 255), new Color32(10, 14, 32, 255),
                        new Color32(255, 255, 255, 26), new Color32(6, 9, 24, 120), 0.95f);
                    Gradient = Glass = true;
                    GlassBlur = 24;
                    Glow = 0.3f;
                    Spotlight = 0.3f;
                    Ripple = 0.5f;
                    Ambient = AmbientEffect.Aurora;
                    AmbientStrength = 0.6f;
                    break;
                case DesktopStyle.Hologram:
                    Paint(new Color32(84, 240, 255, 255), new Color32(64, 130, 255, 255), new Color32(2, 16, 28, 255),
                        new Color32(20, 90, 120, 90), new Color32(2, 22, 36, 150), 0.85f);
                    Glass = true;
                    GlassBlur = 10;
                    GlassDispersion = 0.8f;
                    Glow = 0.5f;
                    BorderBeam = 0.5f;
                    Ripple = 0.6f;
                    Ambient = AmbientEffect.Scanlines;
                    AmbientStrength = 0.6f;
                    break;
                case DesktopStyle.Ember:
                    Paint(new Color32(255, 132, 48, 255), new Color32(255, 58, 88, 255), new Color32(20, 10, 9, 255),
                        new Color32(58, 24, 16, 220), new Color32(30, 14, 11, 230), 0.92f);
                    Gradient = true;
                    Glow = 0.45f;
                    Spotlight = 0.45f;
                    Ripple = 0.6f;
                    Ambient = AmbientEffect.Particles;
                    AmbientStrength = 0.8f;
                    break;
            }
        }
    }
}
