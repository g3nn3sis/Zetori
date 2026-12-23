// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Styling;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal sealed partial class PanelSkin : IDisposable
    {
        internal const int ShadowBlur = 10;
        internal const float ShadowOffset = 3;
        private const float HeaderBandAlpha = 0.1f;
        private const float HeaderBandLiftAlpha = 0.06f;
        private const float BorderRestAlpha = 0.75f;
        private const float RaisedShadowGrowth = 0.35f;
        internal static readonly Color DarkInk = new Color32(16, 18, 26, 255);
        private const int ControlBorder = 1;
        private const int PillRadius = 8;
        private const int DiscDiameter = 18;
        internal const float FadeLength = 10;

        private readonly List<Texture2D> owned = new();
        private readonly float[] sliceX = new float[4];
        private readonly float[] sliceY = new float[4];
        private readonly float[] sliceU = new float[4];
        private readonly float[] sliceV = new float[4];
        private Theme? theme;
        private Texture2D? fill, ring, shadow, frameHighlight, button, field, buttonBody, fieldBody, controlRing, highlight, pill, disc, ramp;
        private Texture2D? check, outline, tick;
        private Texture2D? shine, brightness;
        private int revision = -1;
        private int frameCorner, shadowCorner, controlCorner, pillCorner, borderPixels, controlBorderPixels;
        private float scale = 1;

        internal void Ensure(Theme next, float uiScale)
        {
            if (fill != null && ReferenceEquals(theme, next) && revision == next.SkinRevision && Mathf.Approximately(scale, uiScale)) return;
            Release();
            theme = next;
            revision = next.SkinRevision;
            scale = uiScale;
            int frameRadius = Mathf.RoundToInt(next.CornerRadius * scale);
            borderPixels = SkinMath.Px(next.Border, scale);
            frameCorner = SkinMath.FrameCorner(next.CornerRadius, scale, borderPixels);
            int frameSize = frameCorner * 2 + 2;
            Color background = next.PanelColor;
            fill = Own(Textures.CreateTexture(frameSize, frameSize, background, background, 0, frameRadius));
            ring = Own(Textures.CreateRing(frameSize, borderPixels, frameRadius));
            frameHighlight = Own(Textures.CreateTexture(frameSize, frameSize, Color.white, Color.white, 0, frameRadius));
            int blur = SkinMath.Px(ShadowBlur, scale);
            shadowCorner = frameCorner + blur;
            shadow = Own(Textures.CreateShadow(shadowCorner * 2 + 2, frameRadius, blur));
            int controlRadius = Mathf.RoundToInt(next.ControlRadius * scale);
            controlBorderPixels = SkinMath.Px(ControlBorder, scale);
            controlCorner = SkinMath.FrameCorner(next.ControlRadius, scale, controlBorderPixels);
            int controlSize = controlCorner * 2 + 2;
            button = Own(Textures.CreateTexture(controlSize, controlSize, next.Button, next.Accent, controlBorderPixels, controlRadius));
            field = Own(Textures.CreateTexture(controlSize, controlSize, next.Field, next.Accent, controlBorderPixels, controlRadius));
            buttonBody = Own(Textures.CreateTexture(controlSize, controlSize, next.Button, next.Button, 0, controlRadius));
            fieldBody = Own(Textures.CreateTexture(controlSize, controlSize, next.Field, next.Field, 0, controlRadius));
            controlRing = Own(Textures.CreateRing(controlSize, controlBorderPixels, controlRadius));
            highlight = Own(Textures.CreateTexture(controlSize, controlSize, Color.white, Color.white, 0, controlRadius));
            pillCorner = SkinMath.Px(PillRadius, scale);
            pill = Own(Textures.CreateTexture(pillCorner * 2 + 2, pillCorner * 2 + 2, Color.white, Color.white, 0, pillCorner));
            disc = Own(Textures.CreateDisc(SkinMath.Px(DiscDiameter, scale)));
            int size = SkinMath.Px(12, scale);
            int radius = SkinMath.Px(3, scale);
            check = Own(Textures.CreateTexture(size, size, Color.white, Color.white, 0, radius));
            outline = Own(Textures.CreateRing(size, controlBorderPixels, radius));
            tick = Own(Textures.CreateTick(size));
            ramp = Own(Textures.CreateRamp(Math.Max(2, SkinMath.Px(FadeLength, scale))));
        }

        internal static Color WithAlpha(Color color, float alpha) => new(color.r, color.g, color.b, alpha);

        internal static bool NeedsDarkInk(Color text, Color back) =>
            SkinMath.NeedsDarkInk(SkinMath.Luminance(text.r, text.g, text.b), SkinMath.Luminance(back.r, back.g, back.b));

        internal static Color Tint(Color color)
        {
            Color previous = GUI.color;
            GUI.color = previous * color;
            return previous;
        }

        internal void DrawShadow(Rect area, float strength) => DrawShadow(area, strength, ShadowOffset);

        internal void DrawRaisedShadow(Rect area, float lift)
        {
            float strength = 1 + lift * RaisedShadowGrowth;
            DrawShadow(area, strength, ShadowOffset * strength);
        }

        internal void DrawFrame(Rect area, float headerHeight, float lift, Texture? pane = null, Vector2? pointer = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            bool glass = pane != null;
            float corner = SkinMath.CornerUnits(frameCorner, area.width, area.height, scale);
            if (glass) DrawRounded(area, pane!, Color.white, corner, corner);
            DrawNineSlice(fill!, area, frameCorner);
            DrawAmbient(area, corner);
            if (pointer is { } position) DrawSpotlight(area, position, theme!.Spotlight * Mathf.Clamp01(lift));
            DrawHeaderBand(area, headerHeight, HeaderBandAlpha + HeaderBandLiftAlpha * Mathf.Clamp01(lift));
            if (!glass) DrawSolid(new Rect(area.x + corner, area.y + borderPixels / scale, area.width - corner * 2, 1), new Color(1, 1, 1, theme!.Glass ? 0.28f : 0.07f));
            DrawBorder(area, Mathf.Lerp(BorderRestAlpha, 1, Mathf.Clamp01(lift)) * (glass ? 1 - GlassBorderFade * theme!.GlassShine : 1));
            if (glass) DrawGlass(area, corner);
            DrawBeam(area, corner);
        }

        internal void DrawMenu(Rect area, Texture? pane)
        {
            if (Event.current.type != EventType.Repaint) return;
            float corner = SkinMath.CornerUnits(frameCorner, area.width, area.height, scale);
            if (pane != null) DrawRounded(area, pane, Color.white, corner, corner);
            else
            {
                Color previous = Tint(WithAlpha(theme!.PanelColor, 1));
                DrawNineSlice(frameHighlight!, area, frameCorner);
                GUI.color = previous;
            }
            DrawNineSlice(fill!, area, frameCorner);
            DrawBorder(area, 1);
            if (pane != null) DrawGlass(area, corner);
        }

        internal void DrawControl(Rect area, bool isField, float highlightAlpha)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (theme!.Gradient)
            {
                DrawNineSlice(isField ? fieldBody! : buttonBody!, area, controlCorner);
                DrawGradientShape(controlRing!, area, controlCorner, controlBorderPixels / scale);
            }
            else DrawNineSlice(isField ? field! : button!, area, controlCorner);
            if (highlightAlpha <= 0) return;
            Color previous = Tint(WithAlpha(theme.Gradient ? Color.white : theme.Accent, highlightAlpha));
            if (theme.Gradient) DrawGradientShape(highlight!, area, controlCorner, 0);
            else DrawNineSlice(highlight!, area, controlCorner);
            GUI.color = previous;
        }

        internal void DrawControlSheen(Rect area, float alpha)
        {
            if (Event.current.type != EventType.Repaint || alpha <= 0) return;
            GUI.BeginClip(new Rect(area.x, area.y, area.width, area.height * 0.5f));
            Color previous = Tint(new Color(1, 1, 1, alpha));
            try { DrawNineSlice(highlight!, new Rect(0, 0, area.width, area.height), controlCorner, area.height * 0.5f); }
            finally
            {
                GUI.color = previous;
                GUI.EndClip();
            }
        }

        internal void DrawFocusRing(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (theme!.Gradient)
            {
                DrawGradientShape(controlRing!, area, controlCorner, controlBorderPixels / scale);
                return;
            }
            Color previous = Tint(theme.Accent);
            DrawNineSlice(controlRing!, area, controlCorner);
            GUI.color = previous;
        }

        internal void DrawPill(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = Tint(color);
            DrawNineSlice(pill!, area, pillCorner);
            GUI.color = previous;
        }

        internal void DrawAccentPill(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (theme!.Gradient) DrawGradientShape(pill!, area, pillCorner, 0);
            else DrawPill(area, theme.Accent);
        }

        internal void DrawMark(Rect area, bool selected, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = Tint(selected ? color : WithAlpha(theme!.Text, 0.45f));
            try
            {
                GUI.DrawTexture(area, selected ? check : outline);
                if (!selected) return;
                GUI.color = previous * Ink(color);
                GUI.DrawTexture(area, tick);
            }
            finally { GUI.color = previous; }
        }

        internal void DrawDisc(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = Tint(color);
            GUI.DrawTexture(area, disc);
            GUI.color = previous;
        }

        internal void DrawSolid(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint || area.width <= 0 || area.height <= 0) return;
            Color previous = Tint(color);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        internal void DrawFade(Rect area, bool atTop, Color color)
        {
            if (Event.current.type != EventType.Repaint || area.width <= 0 || area.height <= 0) return;
            Color previous = Tint(color);
            GUI.DrawTextureWithTexCoords(area, ramp!, atTop ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1));
            GUI.color = previous;
        }

        internal void DrawBrightness(Rect area, Color color)
        {
            DrawSolid(area, Color.black);
            Color previous = Tint(color);
            try { GUI.DrawTextureWithTexCoords(area, brightness ??= Own(Textures.CreateBrightness()), new Rect(0.25f, 0, 0.5f, 1)); }
            finally { GUI.color = previous; }
        }

        internal void DrawShimmer(Rect area, float phase)
        {
            const float width = 24;
            shine ??= Own(Textures.CreateShimmer());
            float x = (area.width + width) * phase - width;
            float start = Mathf.Max(0, x);
            float span = Mathf.Min(area.width, x + width) - start;
            if (span <= 0) return;
            Color previous = Tint(new Color(1, 1, 1, 0.18f));
            try
            {
                GUI.DrawTextureWithTexCoords(new Rect(area.x + start, area.y, span, area.height), shine,
                    new Rect((start - x) / width, 0, span / width, 1));
            }
            finally { GUI.color = previous; }
        }

        internal void DrawAccentLine(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (theme!.Gradient) theme.DrawGradient(area);
            else DrawSolid(area, theme.Accent);
        }

        private Color Ink(Color back) => NeedsDarkInk(theme!.Text, back) ? DarkInk : theme.Text;

        private Color Accent(float t) => theme!.Sample(t);

        private void DrawShadow(Rect area, float strength, float offset)
        {
            if (Event.current.type != EventType.Repaint || theme!.Shadow <= 0) return;
            var spread = new Rect(area.x - ShadowBlur, area.y - ShadowBlur + offset, area.width + ShadowBlur * 2, area.height + ShadowBlur * 2);
            Color previous = Tint(new Color(1, 1, 1, theme.Shadow * (theme.Glass ? 0.36f : 1) * strength));
            DrawNineSlice(shadow!, spread, shadowCorner);
            GUI.color = previous;
        }

        private void DrawBorder(Rect area, float alpha)
        {
            if (theme!.Gradient)
            {
                Color outer = Tint(new Color(1, 1, 1, theme.Glass ? alpha : 1));
                DrawGradientShape(ring!, area, frameCorner, borderPixels / scale);
                GUI.color = outer;
                return;
            }
            Color previous = Tint(WithAlpha(theme.Accent, theme.Accent.a * alpha));
            DrawNineSlice(ring!, area, frameCorner);
            GUI.color = previous;
        }

        private void DrawHeaderBand(Rect frame, float height, float alpha)
        {
            Color tint = Accent(0.5f);
            GUI.BeginClip(new Rect(frame.x, frame.y, frame.width, height));
            Color previous = Tint(WithAlpha(tint, tint.a * alpha));
            try { DrawNineSlice(frameHighlight!, new Rect(0, 0, frame.width, frame.height), frameCorner, height); }
            finally
            {
                GUI.color = previous;
                GUI.EndClip();
            }
        }

        private void DrawGradientShape(Texture2D texture, Rect area, int cornerPixels, float thickness)
        {
            if (area.width <= 0 || area.height <= 0) return;
            SetSlices(area, cornerPixels, texture.width);
            for (int row = 0; row <= 2; row += 2)
                for (int column = 0; column <= 2; column += 2)
                    DrawGradientCorner(texture, area, column, row);
            float left = sliceX[0], top = sliceY[0], right = sliceX[3], bottom = sliceY[3];
            float middleWidth = sliceX[2] - sliceX[1];
            float middleHeight = sliceY[2] - sliceY[1];
            float from = (sliceX[1] - left) / area.width, to = 1 - from;
            if (thickness > 0)
            {
                DrawStripe(new Rect(sliceX[1], top, middleWidth, thickness), from, to);
                DrawStripe(new Rect(sliceX[1], bottom - thickness, middleWidth, thickness), from, to);
                DrawSolid(new Rect(left, sliceY[1], thickness, middleHeight), Accent(0));
                DrawSolid(new Rect(right - thickness, sliceY[1], thickness, middleHeight), Accent(1));
                return;
            }
            DrawStripe(new Rect(sliceX[1], top, middleWidth, bottom - top), from, to);
            DrawSolid(new Rect(left, sliceY[1], sliceX[1] - left, middleHeight), Accent(0));
            DrawSolid(new Rect(sliceX[2], sliceY[1], right - sliceX[2], middleHeight), Accent(1));
        }

        private void DrawStripe(Rect target, float from, float to)
        {
            if (target.width <= 0 || target.height <= 0) return;
            theme!.DrawGradient(target, from, to);
        }

        private void DrawGradientCorner(Texture2D texture, Rect area, int column, int row)
        {
            var target = new Rect(sliceX[column], sliceY[row], sliceX[column + 1] - sliceX[column], sliceY[row + 1] - sliceY[row]);
            if (target.width <= 0 || target.height <= 0) return;
            var coordinates = new Rect(sliceU[column], sliceV[row + 1], sliceU[column + 1] - sliceU[column], sliceV[row] - sliceV[row + 1]);
            Color previous = Tint(Accent(area.width > 0 ? Mathf.Clamp01((target.center.x - area.x) / area.width) : 0));
            GUI.DrawTextureWithTexCoords(target, texture, coordinates);
            GUI.color = previous;
        }

        private void DrawNineSlice(Texture2D texture, Rect area, int cornerPixels, float clipHeight = float.PositiveInfinity)
        {
            SetSlices(area, cornerPixels, texture.width);
            for (int row = 0; row < 3; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    var target = new Rect(sliceX[column], sliceY[row], sliceX[column + 1] - sliceX[column], sliceY[row + 1] - sliceY[row]);
                    if (target.width <= 0 || target.height <= 0 || target.y >= clipHeight) continue;
                    var coordinates = new Rect(sliceU[column], sliceV[row + 1], sliceU[column + 1] - sliceU[column], sliceV[row] - sliceV[row + 1]);
                    GUI.DrawTextureWithTexCoords(target, texture, coordinates);
                }
            }
        }

        private void SetSlices(Rect area, int cornerPixels, int textureSize)
        {
            float corner = SkinMath.CornerUnits(cornerPixels, area.width, area.height, scale);
            float uv = corner * scale / textureSize;
            Matrix4x4 view = GUI.matrix;
            SkinMath.Slice(sliceX, area.x, area.width, corner, view.m00);
            SkinMath.Slice(sliceY, area.y, area.height, corner, view.m11);
            Fill(sliceU, 0, uv, 1 - uv, 1);
            Fill(sliceV, 1, 1 - uv, uv, 0);
        }

        private static void Fill(float[] slices, float a, float b, float c, float d)
        {
            slices[0] = a;
            slices[1] = b;
            slices[2] = c;
            slices[3] = d;
        }

        private Texture2D Own(Texture2D texture)
        {
            owned.Add(texture);
            return texture;
        }

        private void Release()
        {
            foreach (var texture in owned) if (texture != null) UnityEngine.Object.Destroy(texture);
            owned.Clear();
            fill = ring = shadow = frameHighlight = button = field = buttonBody = fieldBody = controlRing = highlight = pill = disc = ramp = null;
            check = outline = tick = shine = brightness = null;
            ReleaseEffects();
            revision = -1;
        }

        public void Dispose()
        {
            Release();
            theme = null;
        }
    }
}
