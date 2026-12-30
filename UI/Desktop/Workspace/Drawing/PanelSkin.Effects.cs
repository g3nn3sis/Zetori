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
        private const float StageHaloAlpha = 0.34f, StageHaloShare = 1.25f, StageHaloLift = 0.04f;
        private const float StageFloorAlpha = 0.62f, StageFloorWidth = 0.86f, StageFloorHeight = 0.17f;
        private const int BeamDots = 30;
        private const float BeamSpacing = 4, BeamSize = 13, BeamSpeed = 0.14f;
        private const int ParticleCount = 22;
        private const float ParticleSize = 7;
        private const int RadialSize = 64;
        private const float ScanlinePitch = 3, ScanlineAlpha = 0.16f, SweepHeight = 46, SweepAlpha = 0.22f, SweepSpeed = 0.17f;
        private const float AuroraInterval = 1f / 30;

        private SkinSprite glow = null!, controlGlow = null!, rim = null!, radial = null!;
        private Texture2D? scanlines, aurora, gloss;
        private Color32[]? auroraPixels;
        private float auroraTime = float.NegativeInfinity;
        private readonly Vector3[] particlePlaces = new Vector3[ParticleCount];
        private readonly Color[] particleTints = new Color[ParticleCount];
        private BatchQuad[] particleQuads = Array.Empty<BatchQuad>();
        private Vector2 particleArea;
        private Color particleOuter;
        private float particleTime = float.NegativeInfinity, particleStrength;
        private int glowCorner, controlGlowCorner, rimCorner;

        private void AddEffects(Theme next)
        {
            int radius = Mathf.RoundToInt(next.CornerRadius * scale);
            int blur = SkinMath.Px(GlowBlur, scale);
            glowCorner = frameCorner + blur;
            int size = glowCorner * 2 + 2;
            glow = atlas.Add(size, size, EffectTextures.GlowPixels(size, radius, blur));
            blur = SkinMath.Px(ControlGlowBlur, scale);
            controlGlowCorner = controlCorner + blur;
            size = controlGlowCorner * 2 + 2;
            controlGlow = atlas.Add(size, size, EffectTextures.GlowPixels(size, Mathf.RoundToInt(next.ControlRadius * scale), blur));
            int depth = SkinMath.Px(RimDepth, scale);
            rimCorner = Math.Max(frameCorner, depth);
            size = rimCorner * 2 + 2;
            rim = atlas.Add(size, size, EffectTextures.RimPixels(size, radius, Mathf.Max(1, scale), depth));
            if (next.Gloss) AddBead();
            radial = atlas.Add(RadialSize, RadialSize, EffectTextures.RadialPixels(RadialSize));
        }

        internal void DrawGlow(Rect area, float lift)
        {
            if (Event.current.type != EventType.Repaint || theme!.Glow <= 0 || theme.Gloss) return;
            float breath = theme.Animated ? 1 - GlowBreath * (0.5f + 0.5f * Mathf.Sin(theme.Clock * 1.8f)) : 1;
            DrawHalo(StampShape.Glow, glow, area, GlowBlur, glowCorner, theme.Glow * breath * Mathf.Lerp(GlowRestLevel, 1, Mathf.Clamp01(lift)));
        }

        internal void DrawControlGlow(Rect area, float strength, Color? color = null)
        {
            if (Event.current.type != EventType.Repaint || theme!.Glow <= 0 || strength <= 0 || theme.Gloss && color == null) return;
            DrawHalo(StampShape.ControlGlow, controlGlow, area, ControlGlowBlur, controlGlowCorner, theme.Glow * Mathf.Clamp01(strength), color);
        }

        private void DrawHalo(StampShape shape, SkinSprite sprite, Rect area, float blur, int corner, float alpha, Color? color = null)
        {
            using var scope = batch.Open();
            var spread = new Rect(area.x - blur, area.y - blur, area.width + blur * 2, area.height + blur * 2);
            Color tint = GUI.color;
            bool blended = !color.HasValue && theme!.Gradient;
            if (blended) tint.a *= alpha;
            else tint *= WithAlpha(color ?? theme!.Accent, alpha);
            var key = new StampKey(shape, spread.size, tint, blended ? 1 : 0);
            bool still = !theme!.Cycles;
            if (still && Stamped(key, spread.position)) return;
            if (blended) DrawBlendedHalo(sprite, spread, corner, tint);
            else DrawNineSlice(sprite, spread, corner, tint);
            if (still) Keep(key);
        }

        private void DrawBlendedHalo(SkinSprite sprite, Rect spread, int corner, Color tint)
        {
            SetSlices(spread, corner, sprite.Width);
            float left = sliceX[1], right = sliceX[2], top = sliceY[1], bottom = sliceY[2];
            Color first = tint * Accent(0), last = tint * Accent(1);
            for (int row = 0; row < 3; row += 2)
            {
                float y = sliceY[row], height = sliceY[row + 1] - y;
                float v = sliceV[row + 1], tall = sliceV[row] - v;
                batch.Add(atlas, sprite, new Rect(sliceX[0], y, left - sliceX[0], height), new Rect(0, v, sliceU[1], tall), first, first);
                batch.Add(atlas, sprite, new Rect(right, y, sliceX[3] - right, height), new Rect(sliceU[2], v, 1 - sliceU[2], tall), last, last);
                DrawGradient(sprite, new Rect(left, y, right - left, height), new Rect(0.5f, v, 0, tall), 0, 1, tint);
            }
            batch.Add(atlas, sprite, new Rect(sliceX[0], top, left - sliceX[0], bottom - top), new Rect(0, 0.5f, sliceU[1], 0), first, first);
            batch.Add(atlas, sprite, new Rect(right, top, sliceX[3] - right, bottom - top), new Rect(sliceU[2], 0.5f, 1 - sliceU[2], 0), last, last);
        }

        private void DrawRounded(Rect area, Texture texture, Color color, float topRadius, float bottomRadius)
        {
            batch.Flush();
            GUI.DrawTexture(area, texture, ScaleMode.StretchToFill, true, 0, GUI.color * color, Vector4.zero,
                new Vector4(topRadius, topRadius, bottomRadius, bottomRadius));
        }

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
                aurora = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
            auroraPixels ??= new Color32[size * size];
            auroraTime = now;
            EffectTextures.Aurora(auroraPixels, size, now, theme.Accent, theme.Secondary);
            aurora.SetPixels32(auroraPixels);
            aurora.Apply(false);
            return aurora;
        }

        private void DrawParticles(Rect area, float strength)
        {
            bool moved = MoveParticles(strength);
            Color outer = GUI.color;
            if (!moved && Aligned && area.size == particleArea && outer == particleOuter && particleQuads.Length > 0)
            {
                batch.Stamp(atlas.Texture!, particleQuads, area.position);
                return;
            }
            (particleArea, particleOuter) = (area.size, outer);
            batch.Record(area.position);
            for (int i = 0; i < ParticleCount; i++)
            {
                Vector3 place = particlePlaces[i];
                float extent = place.z;
                Color tint = outer * particleTints[i];
                batch.Add(atlas, radial, new Rect(area.x + place.x * (area.width - extent), area.y + place.y * (area.height - extent), extent, extent), Whole, tint, tint);
            }
            batch.EndRecordInto(ref particleQuads);
        }

        private bool MoveParticles(float strength)
        {
            float clock = theme!.Clock;
            if (clock == particleTime && strength == particleStrength) return false;
            (particleTime, particleStrength) = (clock, strength);
            for (int i = 0; i < ParticleCount; i++)
            {
                var (x, y, size, alpha) = EffectMath.Particle(i, clock);
                particlePlaces[i] = new Vector3(x, y, ParticleSize * size);
                particleTints[i] = WithAlpha(theme.Gradient ? Color.Lerp(theme.Accent, theme.Secondary, x) : theme.Accent, alpha * strength);
            }
            return true;
        }

        private void DrawScanlines(Rect area, float strength)
        {
            if (scanlines == null)
            {
                scanlines = Textures.Build(1, 4, EffectTextures.ScanlinePixels(), true);
                scanlines.wrapMode = TextureWrapMode.Repeat;
            }
            float corner = SkinMath.CornerUnits(frameCorner, area.width, area.height, scale);
            Color color = WithAlpha(theme!.Accent, strength * ScanlineAlpha);
            Rect source = new(0, theme.Clock * 0.4f, 1, area.height / ScanlinePitch);
            DrawMasked(scanlines, area, source, area, corner, color);
            float y = EffectMath.Fraction(theme.Clock * SweepSpeed) * (area.height + SweepHeight) - SweepHeight;
            DrawMasked(null, new Rect(area.x - area.width * 0.25f, area.y + y, area.width * 1.5f, SweepHeight), new Rect(0, 0, 1, 1),
                area, corner, WithAlpha(theme.Accent, strength * SweepAlpha));
        }

        private void DrawSpotlight(Rect area, Vector2 pointer, float strength)
        {
            if (strength <= 0) return;
            float corner = SkinMath.CornerUnits(frameCorner, area.width, area.height, scale);
            var light = new Rect(pointer.x - SpotlightRadius, pointer.y - SpotlightRadius, SpotlightRadius * 2, SpotlightRadius * 2);
            Color color = Color.Lerp(Accent(Mathf.Clamp01((pointer.x - area.x) / Mathf.Max(1, area.width))), Color.white, 0.4f);
            DrawMasked(null, light, new Rect(0, 0, 1, 1), area, corner, WithAlpha(color, strength * SpotlightAlpha));
        }

        internal void DrawRipple(Rect area, Vector2 origin, float progress)
        {
            if (Event.current.type != EventType.Repaint || progress >= 1) return;
            using var scope = batch.Open();
            float reach = new Vector2(Mathf.Max(origin.x, area.width - origin.x), Mathf.Max(origin.y, area.height - origin.y)).magnitude;
            float radius = reach * 1.6f * Easing.OutCubic(progress);
            float corner = SkinMath.CornerUnits(controlCorner, area.width, area.height, scale);
            var wave = new Rect(area.x + origin.x - radius, area.y + origin.y - radius, radius * 2, radius * 2);
            DrawMasked(null, wave, new Rect(0, 0, 1, 1), area, corner,
                WithAlpha(Color.Lerp(Accent(0.5f), Color.white, 0.5f), theme!.Ripple * RippleAlpha * 2 * (1 - progress)));
        }

        internal void DrawStage(Rect area, float floor, float strength)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            float corner = SkinMath.CornerUnits(controlCorner, area.width, area.height, scale);
            Color light = Accent(0.5f);
            float reach = Mathf.Min(area.width, area.height) * StageHaloShare;
            var halo = new Rect(area.center.x - reach * 0.5f, area.center.y - reach * (0.5f + StageHaloLift), reach, reach);
            DrawMasked(null, halo, Whole, area, corner, WithAlpha(light, StageHaloAlpha * strength));
            var size = new Vector2(area.width * StageFloorWidth, area.height * StageFloorHeight);
            var pool = new Rect(area.center.x - size.x * 0.5f, area.y + area.height * floor - size.y * 0.5f, size.x, size.y);
            DrawMasked(null, pool, Whole, area, corner, WithAlpha(Color.Lerp(light, Color.white, 0.35f), StageFloorAlpha * strength));
        }

        private void DrawGlass(Rect area, float corner)
        {
            float shine = theme!.GlassShine;
            if (shine <= 0) return;
            float height = Mathf.Min(area.height, Mathf.Max(24, area.height * GlossShare));
            gloss ??= Textures.CreateGloss(64);
            DrawRounded(new Rect(area.x, area.y, area.width, height), gloss, new Color(1, 1, 1, shine * GlossAlpha), corner, 0);
            DrawNineSlice(rim, area, rimCorner, GUI.color * new Color(1, 1, 1, shine));
        }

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
                Color tint = outer * WithAlpha(color, strength * fade * fade * 0.75f);
                batch.Add(atlas, radial, new Rect(area.x + x - size / 2, area.y + y - size / 2, size, size), Whole, tint, tint);
            }
        }

        private void DrawMasked(Texture? texture, Rect target, Rect source, Rect shape, float corner, Color color)
        {
            Color tint = GUI.color * color;
            int rows = Mathf.RoundToInt(corner * scale);
            float edge = rows / scale;
            for (int row = 0; row < rows; row++)
            {
                float inset = EffectMath.RowInset((row + 0.5f) / scale, corner);
                float width = shape.width - inset * 2;
                DrawPart(texture, target, source, new Rect(shape.x + inset, shape.y + row / scale, width, 1 / scale), tint);
                DrawPart(texture, target, source, new Rect(shape.x + inset, shape.yMax - (row + 1) / scale, width, 1 / scale), tint);
            }
            DrawPart(texture, target, source, new Rect(shape.x, shape.y + edge, shape.width, shape.height - edge * 2), tint);
        }

        private void DrawPart(Texture? texture, Rect target, Rect source, Rect clip, Color tint)
        {
            float left = Mathf.Max(target.x, clip.x), right = Mathf.Min(target.xMax, clip.xMax);
            float top = Mathf.Max(target.y, clip.y), bottom = Mathf.Min(target.yMax, clip.yMax);
            if (right <= left || bottom <= top) return;
            float u = source.width / target.width, v = source.height / target.height;
            var area = new Rect(left, top, right - left, bottom - top);
            var part = new Rect(source.x + (left - target.x) * u, source.y + (target.yMax - bottom) * v, (right - left) * u, (bottom - top) * v);
            if (texture != null) batch.Add(texture, area, part, tint, tint);
            else batch.Add(atlas, radial, area, part, tint, tint);
        }

        private void ReleaseEffects()
        {
            Discard(ref scanlines);
            Discard(ref aurora);
            Discard(ref gloss);
            Discard(ref shade);
            Discard(ref towardsRight);
            Discard(ref towardsLeft);
            auroraTime = particleTime = float.NegativeInfinity;
        }

        private static void Discard(ref Texture2D? texture)
        {
            if (texture is not null && texture != null) UnityEngine.Object.Destroy(texture);
            texture = null;
        }
    }
}
