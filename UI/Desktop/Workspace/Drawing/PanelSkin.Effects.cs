// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Styling;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal sealed partial class PanelSkin
    {
        private const int GlowBlur = 26, ControlGlowBlur = 8, RimDepth = 14;
        private const float GlowRestLevel = 0.6f, GlowBreath = 0.18f;
        private const float GlassBorderFade = 0.7f;
        private const float GlossAlpha = 0.16f, GlossShare = 0.45f;
        private const float SpotlightRadius = 130, SpotlightAlpha = 0.3f;
        private const float RippleAlpha = 0.34f;
        private const int BeamDots = 30;
        private const float BeamSpacing = 4, BeamSize = 13, BeamSpeed = 0.14f;
        private const int ParticleCount = 22;
        private const float ParticleSize = 7;
        private const float ScanlinePitch = 3, ScanlineAlpha = 0.16f, SweepHeight = 46, SweepAlpha = 0.22f, SweepSpeed = 0.17f;
        private const int MaximumGlowSegments = 32;
        private const float GlowSegmentWidth = 5;
        private const float AuroraInterval = 1f / 30;

        private Texture2D? glow, controlGlow, rim, radial, scanlines, aurora, gloss;
        private Color32[]? auroraPixels;
        private float auroraTime = float.NegativeInfinity;
        private int glowCorner, controlGlowCorner, rimCorner;

        internal void DrawGlow(Rect area, float lift)
        {
            if (Event.current.type != EventType.Repaint || theme!.Glow <= 0) return;
            if (glow == null)
            {
                int blur = SkinMath.Px(GlowBlur, scale);
                glowCorner = frameCorner + blur;
                glow = Own(Textures.Build(glowCorner * 2 + 2, glowCorner * 2 + 2,
                    EffectTextures.GlowPixels(glowCorner * 2 + 2, Mathf.RoundToInt(theme.CornerRadius * scale), blur)));
            }
            float breath = theme.Animated ? 1 - GlowBreath * (0.5f + 0.5f * Mathf.Sin(theme.Clock * 1.8f)) : 1;
            DrawHalo(glow, area, GlowBlur, glowCorner, theme.Glow * breath * Mathf.Lerp(GlowRestLevel, 1, Mathf.Clamp01(lift)));
        }

        internal void DrawControlGlow(Rect area, float strength, Color? color = null)
        {
            if (Event.current.type != EventType.Repaint || theme!.Glow <= 0 || strength <= 0) return;
            if (controlGlow == null)
            {
                int blur = SkinMath.Px(ControlGlowBlur, scale);
                controlGlowCorner = controlCorner + blur;
                controlGlow = Own(Textures.Build(controlGlowCorner * 2 + 2, controlGlowCorner * 2 + 2,
                    EffectTextures.GlowPixels(controlGlowCorner * 2 + 2, Mathf.RoundToInt(theme.ControlRadius * scale), blur)));
            }
            DrawHalo(controlGlow, area, ControlGlowBlur, controlGlowCorner, theme.Glow * Mathf.Clamp01(strength), color);
        }

        private void DrawHalo(Texture2D texture, Rect area, float blur, int corner, float alpha, Color? color = null)
        {
            var spread = new Rect(area.x - blur, area.y - blur, area.width + blur * 2, area.height + blur * 2);
            Color previous = GUI.color;
            if (color.HasValue || !theme!.Gradient)
            {
                Tint(WithAlpha(color ?? theme!.Accent, alpha));
                DrawNineSlice(texture, spread, corner);
                GUI.color = previous;
                return;
            }
            SetSlices(spread, corner, texture.width);
            float left = sliceX[1], right = sliceX[2], top = sliceY[1], bottom = sliceY[2];
            int segments = Mathf.Clamp(Mathf.CeilToInt((right - left) / GlowSegmentWidth), 1, MaximumGlowSegments);
            for (int row = 0; row < 3; row += 2)
            {
                float y = sliceY[row], height = sliceY[row + 1] - y;
                float v = sliceV[row + 1], tall = sliceV[row] - v;
                Halo(texture, new Rect(sliceX[0], y, left - sliceX[0], height), new Rect(0, v, sliceU[1], tall), 0, alpha);
                Halo(texture, new Rect(right, y, sliceX[3] - right, height), new Rect(sliceU[2], v, 1 - sliceU[2], tall), 1, alpha);
                float before = left;
                for (int part = 1; part <= segments; part++)
                {
                    float after = part == segments ? right : left + Mathf.Round((right - left) * part / segments * scale) / scale;
                    Halo(texture, new Rect(before, y, after - before, height), new Rect(0.5f, v, 0, tall),
                        (part - 0.5f) / segments, alpha);
                    before = after;
                }
            }
            Halo(texture, new Rect(sliceX[0], top, left - sliceX[0], bottom - top), new Rect(0, 0.5f, sliceU[1], 0), 0, alpha);
            Halo(texture, new Rect(right, top, sliceX[3] - right, bottom - top), new Rect(sliceU[2], 0.5f, 1 - sliceU[2], 0), 1, alpha);
            GUI.color = previous;
        }

        private void Halo(Texture2D texture, Rect target, Rect source, float across, float alpha)
        {
            if (target.width <= 0 || target.height <= 0) return;
            Color previous = Tint(WithAlpha(Accent(across), alpha));
            GUI.DrawTextureWithTexCoords(target, texture, source);
            GUI.color = previous;
        }

        private void DrawRounded(Rect area, Texture texture, Color color, float topRadius, float bottomRadius) =>
            GUI.DrawTexture(area, texture, ScaleMode.StretchToFill, true, 0, GUI.color * color, Vector4.zero,
                new Vector4(topRadius, topRadius, bottomRadius, bottomRadius));

        private void DrawAmbient(Rect area, float corner)
        {
            float strength = theme!.AmbientStrength;
            if (strength <= 0) return;
            switch (theme.Ambient)
            {
                case AmbientEffect.Aurora:
                    DrawRounded(area, AuroraTexture(), new Color(1, 1, 1, strength), corner, corner);
                    break;
                case AmbientEffect.Particles:
                    DrawParticles(area, strength);
                    break;
                case AmbientEffect.Scanlines:
                    DrawScanlines(area, strength);
                    break;
            }
        }

        private Texture2D AuroraTexture()
        {
            const int size = EffectTextures.AuroraSize;
            float now = theme!.Clock;
            if (aurora != null && Mathf.Abs(now - auroraTime) < AuroraInterval) return aurora;
            if (aurora == null)
                aurora = Own(new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                });
            auroraPixels ??= new Color32[size * size];
            auroraTime = now;
            EffectTextures.Aurora(auroraPixels, size, now, theme.Accent, theme.Secondary);
            aurora.SetPixels32(auroraPixels);
            aurora.Apply(false);
            return aurora;
        }

        private void DrawParticles(Rect area, float strength)
        {
            Color outer = GUI.color;
            for (int i = 0; i < ParticleCount; i++)
            {
                var (x, y, size, alpha) = EffectMath.Particle(i, theme!.Clock);
                float extent = ParticleSize * size;
                Tint(WithAlpha(theme.Gradient ? Color.Lerp(theme.Accent, theme.Secondary, x) : theme.Accent, alpha * strength));
                GUI.DrawTexture(new Rect(area.x + x * (area.width - extent), area.y + y * (area.height - extent), extent, extent), Radial());
                GUI.color = outer;
            }
        }

        private void DrawScanlines(Rect area, float strength)
        {
            if (scanlines == null)
            {
                scanlines = Own(Textures.Build(1, 4, EffectTextures.ScanlinePixels()));
                scanlines.wrapMode = TextureWrapMode.Repeat;
            }
            float corner = SkinMath.CornerUnits(frameCorner, area.width, area.height, scale);
            Color color = WithAlpha(theme!.Accent, strength * ScanlineAlpha);
            Rect source = new(0, theme.Clock * 0.4f, 1, area.height / ScanlinePitch);
            DrawMasked(scanlines, area, source, area, corner, color);
            float y = EffectMath.Fraction(theme.Clock * SweepSpeed) * (area.height + SweepHeight) - SweepHeight;
            DrawMasked(Radial(), new Rect(area.x - area.width * 0.25f, area.y + y, area.width * 1.5f, SweepHeight), new Rect(0, 0, 1, 1),
                area, corner, WithAlpha(theme.Accent, strength * SweepAlpha));
        }

        private void DrawSpotlight(Rect area, Vector2 pointer, float strength)
        {
            if (strength <= 0) return;
            float corner = SkinMath.CornerUnits(frameCorner, area.width, area.height, scale);
            var light = new Rect(pointer.x - SpotlightRadius, pointer.y - SpotlightRadius, SpotlightRadius * 2, SpotlightRadius * 2);
            Color color = Color.Lerp(Accent(Mathf.Clamp01((pointer.x - area.x) / Mathf.Max(1, area.width))), Color.white, 0.4f);
            DrawMasked(Radial(), light, new Rect(0, 0, 1, 1), area, corner, WithAlpha(color, strength * SpotlightAlpha));
        }

        internal void DrawRipple(Rect area, Vector2 origin, float progress)
        {
            if (Event.current.type != EventType.Repaint || progress >= 1) return;
            float reach = new Vector2(Mathf.Max(origin.x, area.width - origin.x), Mathf.Max(origin.y, area.height - origin.y)).magnitude;
            float radius = reach * 1.6f * Easing.OutCubic(progress);
            float corner = SkinMath.CornerUnits(controlCorner, area.width, area.height, scale);
            var wave = new Rect(area.x + origin.x - radius, area.y + origin.y - radius, radius * 2, radius * 2);
            DrawMasked(Radial(), wave, new Rect(0, 0, 1, 1), area, corner,
                WithAlpha(Color.Lerp(Accent(0.5f), Color.white, 0.5f), theme!.Ripple * RippleAlpha * 2 * (1 - progress)));
        }

        private void DrawGlass(Rect area, float corner)
        {
            float shine = theme!.GlassShine;
            if (shine <= 0) return;
            float height = Mathf.Min(area.height, Mathf.Max(24, area.height * GlossShare));
            DrawRounded(new Rect(area.x, area.y, area.width, height), GlossTexture(), new Color(1, 1, 1, shine * GlossAlpha), corner, 0);
            if (rim == null)
            {
                int depth = SkinMath.Px(RimDepth, scale);
                rimCorner = Math.Max(frameCorner, depth);
                rim = Own(Textures.Build(rimCorner * 2 + 2, rimCorner * 2 + 2, EffectTextures.RimPixels(rimCorner * 2 + 2,
                    Mathf.RoundToInt(theme.CornerRadius * scale), Mathf.Max(1, scale), depth)));
            }
            Color previous = Tint(new Color(1, 1, 1, shine));
            DrawNineSlice(rim, area, rimCorner);
            GUI.color = previous;
        }

        private Texture2D GlossTexture() => gloss ??= Own(Textures.CreateGloss(64));

        private void DrawBeam(Rect area, float corner)
        {
            float strength = theme!.BorderBeam;
            if (strength <= 0 || theme.ReducedMotion) return;
            float length = 2 * (area.width + area.height);
            float head = theme.Clock * BeamSpeed;
            Color outer = GUI.color;
            for (int i = BeamDots - 1; i >= 0; i--)
            {
                float tail = i / (float)BeamDots;
                var (x, y) = EffectMath.Perimeter(area.width, area.height, corner, head - i * BeamSpacing / length);
                float size = BeamSize * (1 - tail * 0.6f), fade = 1 - tail;
                Color color = Color.Lerp(Color.Lerp(theme.Accent, Color.white, 0.55f), theme.Gradient ? theme.Secondary : theme.Accent, Mathf.Min(1, tail * 2));
                Tint(WithAlpha(color, strength * fade * fade * 0.75f));
                GUI.DrawTexture(new Rect(area.x + x - size / 2, area.y + y - size / 2, size, size), Radial());
                GUI.color = outer;
            }
        }

        private Texture2D Radial() => radial ??= Own(Textures.Build(64, 64, EffectTextures.RadialPixels(64)));

        private void DrawMasked(Texture2D texture, Rect target, Rect source, Rect shape, float corner, Color color)
        {
            Color previous = Tint(color);
            int rows = Mathf.RoundToInt(corner * scale);
            float edge = rows / scale;
            for (int row = 0; row < rows; row++)
            {
                float inset = EffectMath.RowInset((row + 0.5f) / scale, corner);
                float width = shape.width - inset * 2;
                DrawPart(texture, target, source, new Rect(shape.x + inset, shape.y + row / scale, width, 1 / scale));
                DrawPart(texture, target, source, new Rect(shape.x + inset, shape.yMax - (row + 1) / scale, width, 1 / scale));
            }
            DrawPart(texture, target, source, new Rect(shape.x, shape.y + edge, shape.width, shape.height - edge * 2));
            GUI.color = previous;
        }

        private static void DrawPart(Texture2D texture, Rect target, Rect source, Rect clip)
        {
            float left = Mathf.Max(target.x, clip.x), right = Mathf.Min(target.xMax, clip.xMax);
            float top = Mathf.Max(target.y, clip.y), bottom = Mathf.Min(target.yMax, clip.yMax);
            if (right <= left || bottom <= top) return;
            float u = source.width / target.width, v = source.height / target.height;
            GUI.DrawTextureWithTexCoords(new Rect(left, top, right - left, bottom - top), texture,
                new Rect(source.x + (left - target.x) * u, source.y + (target.yMax - bottom) * v, (right - left) * u, (bottom - top) * v));
        }

        private void ReleaseEffects()
        {
            glow = controlGlow = rim = radial = scanlines = aurora = gloss = null;
            auroraTime = float.NegativeInfinity;
        }
    }
}
