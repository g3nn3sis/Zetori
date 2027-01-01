// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Styling;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal sealed partial class WindowSkin
    {
        private const int GlowBlur = 8, RadialSize = 64;
        private const float RippleAlpha = 0.34f;
        private const float StageHaloAlpha = 0.34f, StageHaloShare = 1.25f, StageHaloLift = 0.04f;
        private const float StageFloorAlpha = 0.62f, StageFloorWidth = 0.86f, StageFloorHeight = 0.17f;
        private SkinSprite glow = null!, radial = null!;
        private int glowCorner;

        private void AddEffects(Theme next)
        {
            int blur = SkinMath.Px(GlowBlur, scale);
            glowCorner = controlCorner + blur;
            int size = glowCorner * 2 + 2;
            glow = atlas.Add(size, size, EffectTextures.GlowPixels(size, Mathf.RoundToInt(next.ControlRadius * scale), blur));
            radial = atlas.Add(RadialSize, RadialSize, EffectTextures.RadialPixels(RadialSize));
        }

        internal void DrawGlow(Rect area, float strength, Color color)
        {
            if (Event.current.type != EventType.Repaint || theme!.Glow <= 0 || strength <= 0) return;
            using var scope = batch.Open();
            var spread = new Rect(area.x - GlowBlur, area.y - GlowBlur, area.width + GlowBlur * 2, area.height + GlowBlur * 2);
            Color tint = GUI.color * WithAlpha(color, theme.Glow * Mathf.Clamp01(strength));
            var key = new StampKey(StampShape.Glow, spread.size, tint);
            if (Stamped(key, spread.position)) return;
            DrawNineSlice(glow, spread, glowCorner, tint);
            Keep(key);
        }

        private void DrawRounded(Rect area, Texture texture, Color color, float topRadius, float bottomRadius)
        {
            batch.Flush();
            GUI.DrawTexture(area, texture, ScaleMode.StretchToFill, true, 0, GUI.color * color, Vector4.zero,
                new Vector4(topRadius, topRadius, bottomRadius, bottomRadius));
        }

        internal void DrawRipple(Rect area, Vector2 origin, float progress)
        {
            if (Event.current.type != EventType.Repaint || progress >= 1) return;
            using var scope = batch.Open();
            float reach = new Vector2(Mathf.Max(origin.x, area.width - origin.x), Mathf.Max(origin.y, area.height - origin.y)).magnitude;
            float radius = reach * 1.6f * Easing.OutCubic(progress);
            float corner = SkinMath.CornerUnits(controlCorner, area.width, area.height, scale);
            var wave = new Rect(area.x + origin.x - radius, area.y + origin.y - radius, radius * 2, radius * 2);
            DrawMasked(wave, new Rect(0, 0, 1, 1), area, corner,
                WithAlpha(Color.Lerp(theme!.Accent, Color.white, 0.5f), theme.Ripple * RippleAlpha * 2 * (1 - progress)));
        }

        internal void DrawStage(Rect area, float floor, float strength)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            float corner = SkinMath.CornerUnits(controlCorner, area.width, area.height, scale);
            Color light = theme!.Accent;
            float reach = Mathf.Min(area.width, area.height) * StageHaloShare;
            var halo = new Rect(area.center.x - reach * 0.5f, area.center.y - reach * (0.5f + StageHaloLift), reach, reach);
            DrawMasked(halo, Whole, area, corner, WithAlpha(light, StageHaloAlpha * strength));
            var size = new Vector2(area.width * StageFloorWidth, area.height * StageFloorHeight);
            var pool = new Rect(area.center.x - size.x * 0.5f, area.y + area.height * floor - size.y * 0.5f, size.x, size.y);
            DrawMasked(pool, Whole, area, corner, WithAlpha(Color.Lerp(light, Color.white, 0.35f), StageFloorAlpha * strength));
        }

        private void DrawMasked(Rect target, Rect source, Rect shape, float corner, Color color)
        {
            Color tint = GUI.color * color;
            int rows = Mathf.RoundToInt(corner * scale);
            float edge = rows / scale;
            for (int row = 0; row < rows; row++)
            {
                float inset = EffectMath.RowInset((row + 0.5f) / scale, corner);
                float width = shape.width - inset * 2;
                DrawPart(target, source, new Rect(shape.x + inset, shape.y + row / scale, width, 1 / scale), tint);
                DrawPart(target, source, new Rect(shape.x + inset, shape.yMax - (row + 1) / scale, width, 1 / scale), tint);
            }
            DrawPart(target, source, new Rect(shape.x, shape.y + edge, shape.width, shape.height - edge * 2), tint);
        }

        private void DrawPart(Rect target, Rect source, Rect clip, Color tint)
        {
            float left = Mathf.Max(target.x, clip.x), right = Mathf.Min(target.xMax, clip.xMax);
            float top = Mathf.Max(target.y, clip.y), bottom = Mathf.Min(target.yMax, clip.yMax);
            if (right <= left || bottom <= top) return;
            float u = source.width / target.width, v = source.height / target.height;
            var area = new Rect(left, top, right - left, bottom - top);
            var part = new Rect(source.x + (left - target.x) * u, source.y + (target.yMax - bottom) * v, (right - left) * u, (bottom - top) * v);
            batch.Add(atlas, radial, area, part, tint, tint);
        }

        private void ReleaseEffects()
        {
            Discard(ref shade);
            Discard(ref towardsRight);
            Discard(ref towardsLeft);
        }

        private static void Discard(ref Texture2D? texture)
        {
            if (texture is not null && texture != null) UnityEngine.Object.Destroy(texture);
            texture = null;
        }
    }
}
