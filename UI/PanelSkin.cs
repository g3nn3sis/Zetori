// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Gradients;
using UnityEngine;

namespace Zetori.UI
{
    internal sealed class PanelSkin : IDisposable
    {
        internal const int CornerRadius = 12;
        internal const int BorderThickness = 2;
        internal const int ShadowBlur = 10;
        internal const float ShadowOffset = 3f;
        internal const float ShadowAlpha = 0.5f;
        private const int ControlCorner = 5;
        private const int ControlBorder = 1;
        private const int PillRadius = 8;
        private const int DiscDiameter = 18;
        internal const int CheckboxSize = 12;
        private const int CheckboxCorner = 3;
        private const float CheckboxIdleAlpha = 0.45f;
        internal const int TickboxSize = 18;
        private const int TickboxCorner = 3;
        private const int TickboxBorder = 2;
        internal const byte BackgroundShade = 10;
        private const float DiagonalRowHeight = 2f;
        private const float HeaderBandAlpha = 0.1f;
        private const float HeaderBandLiftAlpha = 0.06f;
        private const float GlassLineAlpha = 0.07f;
        private const float GlassLineHeight = 1f;
        private const float BorderRestAlpha = 0.75f;
        private const float RaisedShadowGrowth = 0.35f;
        private const float ScrollFadeHeight = 10f;
        private const int ScrollFadePixels = 16;
        private const int ShimmerPixels = 32;
        private const float ShimmerWidth = 24f;
        private const float ShimmerAlpha = 0.18f;

        private static readonly Color32 ButtonColor = new Color32(20, 5, 8, 190);
        private static readonly Color32 FieldColor = new Color32(20, 20, 20, 230);

        private static readonly Rect FlippedCoordinates = new Rect(0f, 1f, 1f, -1f);

        private readonly float[] sliceX = new float[4];
        private readonly float[] sliceY = new float[4];
        private readonly float[] sliceU = new float[4];
        private readonly float[] sliceV = new float[4];
        private float scale;
        private float opacity;
        private Color32 accent;
        private Texture2D? fill, ring, shadow, button, field, buttonBody, fieldBody, controlRing, highlight, pill, disc, checkBody, checkRing, checkMark, frameHighlight, scrollFade, shimmer, tickBody, tickRing, tickMark;
        private int frameCorner, shadowCorner, controlCorner, pillCorner, borderPixels, controlBorderPixels;

        internal float Scale => scale;

        internal void Ensure(float uiScale, float panelOpacity, Color32 accentColor)
        {
            if (!Mathf.Approximately(uiScale, scale) || !Mathf.Approximately(panelOpacity, opacity)) DestroyTextures();
            bool accentChanged = !accent.Equals(accentColor);
            scale = uiScale;
            opacity = panelOpacity;
            accent = accentColor;
            if (fill != null)
            {
                if (accentChanged) RebuildAccentTextures();
                return;
            }
            frameCorner = Px(CornerRadius);
            borderPixels = Px(BorderThickness);
            int frameSize = frameCorner * 2 + 2;
            var background = new Color32(BackgroundShade, BackgroundShade, BackgroundShade, (byte)Mathf.RoundToInt(255f * opacity));
            fill = Textures.CreateTexture(frameSize, frameSize, background, background, 0, frameCorner);
            ring = Textures.CreateRing(frameSize, borderPixels, frameCorner);
            shadowCorner = Px(CornerRadius + ShadowBlur);
            shadow = Textures.CreateShadow(shadowCorner * 2 + 2, frameCorner, Px(ShadowBlur));
            controlCorner = Px(ControlCorner);
            controlBorderPixels = Px(ControlBorder);
            int controlSize = controlCorner * 2 + 2;
            CreateAccentTextures();
            buttonBody = Textures.CreateTexture(controlSize, controlSize, ButtonColor, ButtonColor, 0, controlCorner);
            fieldBody = Textures.CreateTexture(controlSize, controlSize, FieldColor, FieldColor, 0, controlCorner);
            controlRing = Textures.CreateRing(controlSize, controlBorderPixels, controlCorner);
            highlight = Textures.CreateTexture(controlSize, controlSize, Color.white, Color.white, 0, controlCorner);
            pillCorner = Px(PillRadius);
            int pillSize = pillCorner * 2 + 2;
            pill = Textures.CreateTexture(pillSize, pillSize, Color.white, Color.white, 0, pillCorner);
            disc = Textures.CreateDisc(Px(DiscDiameter));
            int checkboxPixels = Px(CheckboxSize);
            checkBody = Textures.CreateTexture(checkboxPixels, checkboxPixels, Color.white, Color.white, 0, Px(CheckboxCorner));
            checkRing = Textures.CreateRing(checkboxPixels, Px(ControlBorder), Px(CheckboxCorner));
            checkMark = Textures.CreateCheckMark(checkboxPixels);
            int tickboxPixels = Px(TickboxSize);
            tickBody = Textures.CreateTexture(tickboxPixels, tickboxPixels, Color.white, Color.white, 0, Px(TickboxCorner));
            tickRing = Textures.CreateRing(tickboxPixels, Px(TickboxBorder), Px(TickboxCorner));
            tickMark = Textures.CreateCheckMark(tickboxPixels);
            frameHighlight = Textures.CreateTexture(frameSize, frameSize, Color.white, Color.white, 0, frameCorner);
            float shade = BackgroundShade / 255f;
            scrollFade = Textures.CreateGradient(t => new Color(shade, shade, shade, opacity * (1f - t)), ScrollFadePixels, true);
            shimmer = Textures.CreateGradient(t => new Color(1f, 1f, 1f, Mathf.Sin(t * Mathf.PI)), ShimmerPixels, false);
        }

        private void RebuildAccentTextures()
        {
            if (button != null) UnityEngine.Object.Destroy(button);
            if (field != null) UnityEngine.Object.Destroy(field);
            CreateAccentTextures();
        }

        private void CreateAccentTextures()
        {
            int controlSize = controlCorner * 2 + 2;
            button = Textures.CreateTexture(controlSize, controlSize, ButtonColor, accent, controlBorderPixels, controlCorner);
            field = Textures.CreateTexture(controlSize, controlSize, FieldColor, accent, controlBorderPixels, controlCorner);
        }

        private int Px(float units) => Mathf.Max(1, Mathf.RoundToInt(units * scale));

        internal void DrawShadow(Rect area, float strength) => DrawShadow(area, strength, ShadowOffset);

        internal void DrawRaisedShadow(Rect area, float lift)
        {
            float strength = 1f + lift * RaisedShadowGrowth;
            DrawShadow(area, strength, ShadowOffset * strength);
        }

        private void DrawShadow(Rect area, float strength, float offset)
        {
            if (Event.current.type != EventType.Repaint) return;
            var spread = new Rect(area.x - ShadowBlur, area.y - ShadowBlur + offset, area.width + ShadowBlur * 2f, area.height + ShadowBlur * 2f);
            Color previous = Tint(new Color(1f, 1f, 1f, ShadowAlpha * strength));
            DrawNineSlice(shadow!, spread, shadowCorner);
            GUI.color = previous;
        }

        internal void DrawFrame(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            DrawNineSlice(fill!, area, frameCorner);
            DrawBorder(area, 1f);
        }

        internal void DrawPanelFrame(Rect area, float headerHeight, float lift)
        {
            if (Event.current.type != EventType.Repaint) return;
            DrawNineSlice(fill!, area, frameCorner);
            DrawHeaderBand(area, headerHeight, HeaderBandAlpha + HeaderBandLiftAlpha * Mathf.Clamp01(lift));
            DrawSolid(new Rect(area.x + CornerRadius, area.y + borderPixels / scale, area.width - CornerRadius * 2f, GlassLineHeight), new Color(1f, 1f, 1f, GlassLineAlpha));
            DrawBorder(area, Mathf.Lerp(BorderRestAlpha, 1f, Mathf.Clamp01(lift)));
        }

        private void DrawBorder(Rect area, float alpha)
        {
            if (PanelGradient.Active)
            {
                DrawGradientBorder(area);
                return;
            }
            Color color = accent;
            Color previous = Tint(WithAlpha(color, color.a * alpha));
            DrawNineSlice(ring!, area, frameCorner);
            GUI.color = previous;
        }

        internal void DrawHeaderBand(Rect frame, float height, float alpha)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color tint = PanelGradient.Active ? PanelGradient.SampleAt(0.5f, 0f) : accent;
            GUI.BeginClip(new Rect(frame.x, frame.y, frame.width, height));
            Color previous = Tint(WithAlpha(tint, tint.a * alpha));
            DrawNineSlice(frameHighlight!, new Rect(0f, 0f, frame.width, frame.height), frameCorner);
            GUI.color = previous;
            GUI.EndClip();
        }

        internal void DrawControlSheen(Rect area, float alpha)
        {
            if (Event.current.type != EventType.Repaint || alpha <= 0f) return;
            GUI.BeginClip(new Rect(area.x, area.y, area.width, area.height * 0.5f));
            Color previous = Tint(new Color(1f, 1f, 1f, alpha));
            DrawNineSlice(highlight!, new Rect(0f, 0f, area.width, area.height), controlCorner);
            GUI.color = previous;
            GUI.EndClip();
        }

        internal void DrawFocusRing(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (PanelGradient.Active)
            {
                DrawGradientShape(controlRing!, area, area, controlCorner, controlBorderPixels / scale, 1f);
                return;
            }
            Color previous = Tint(accent);
            DrawNineSlice(controlRing!, area, controlCorner);
            GUI.color = previous;
        }

        internal void DrawScrollFade(Rect viewport, bool atTop)
        {
            if (Event.current.type != EventType.Repaint) return;
            var strip = new Rect(viewport.x, atTop ? viewport.y : viewport.yMax - ScrollFadeHeight, viewport.width, ScrollFadeHeight);
            if (atTop) GUI.DrawTexture(strip, scrollFade);
            else GUI.DrawTextureWithTexCoords(strip, scrollFade, FlippedCoordinates);
        }

        internal void DrawShimmer(Rect fillArea, float phase)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.BeginClip(fillArea);
            Color previous = Tint(new Color(1f, 1f, 1f, ShimmerAlpha));
            GUI.DrawTexture(new Rect(Mathf.Lerp(-ShimmerWidth, fillArea.width, phase), 0f, ShimmerWidth, fillArea.height), shimmer);
            GUI.color = previous;
            GUI.EndClip();
        }

        internal void DrawControl(Rect area, bool isField, float highlightAlpha) => DrawControl(area, isField, highlightAlpha, area);

        internal void DrawControl(Rect area, bool isField, float highlightAlpha, Rect gradientSpan)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (PanelGradient.Active)
            {
                DrawNineSlice(isField ? fieldBody! : buttonBody!, area, controlCorner);
                DrawGradientShape(controlRing!, area, gradientSpan, controlCorner, controlBorderPixels / scale, 1f);
                if (highlightAlpha > 0f) DrawGradientShape(highlight!, area, gradientSpan, controlCorner, 0f, highlightAlpha);
                return;
            }
            DrawNineSlice(isField ? field! : button!, area, controlCorner);
            if (highlightAlpha <= 0f) return;
            Color previous = Tint(WithAlpha(accent, highlightAlpha));
            DrawNineSlice(highlight!, area, controlCorner);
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
            if (!PanelGradient.Active)
            {
                DrawPill(area, accent);
                return;
            }
            DrawGradientShape(pill!, area, area, pillCorner, 0f, 1f);
        }

        internal void DrawSolid(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = Tint(color);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        internal void DrawDisc(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = Tint(color);
            GUI.DrawTexture(area, disc);
            GUI.color = previous;
        }

        internal void DrawCheckbox(Rect area, bool isChecked, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = Tint(isChecked ? color : new Color(1f, 1f, 1f, CheckboxIdleAlpha));
            GUI.DrawTexture(area, isChecked ? checkBody : checkRing);
            GUI.color = previous;
            if (isChecked) GUI.DrawTexture(area, checkMark);
        }

        internal void DrawTickbox(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = Tint(FieldColor);
            GUI.DrawTexture(area, tickBody);
            GUI.color = previous;
            GUI.DrawTexture(area, tickRing);
            GUI.DrawTexture(area, tickMark);
        }

        internal void DrawAccentLine(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!PanelGradient.Active)
            {
                Color previous = Tint(accent);
                GUI.DrawTexture(area, Texture2D.whiteTexture);
                GUI.color = previous;
                return;
            }
            GUI.DrawTextureWithTexCoords(area, PanelGradient.Horizontal, PanelGradient.HorizontalRange(0f, 1f));
        }

        internal static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        internal static Color Tint(Color color)
        {
            Color previous = GUI.color;
            GUI.color = previous * color;
            return previous;
        }

        private void DrawGradientBorder(Rect area) => DrawGradientShape(ring!, area, area, frameCorner, borderPixels / scale, 1f);

        private void DrawGradientShape(Texture2D texture, Rect area, Rect span, int cornerPixels, float thickness, float alpha)
        {
            for (int row = 0; row <= 2; row += 2)
                for (int column = 0; column <= 2; column += 2)
                    DrawGradientCorner(texture, area, span, cornerPixels, column, row, alpha);
            float corner = CornerUnits(cornerPixels, area);
            float middleWidth = area.width - corner * 2f;
            float middleHeight = area.height - corner * 2f;
            if (thickness > 0f)
            {
                DrawGradientRect(new Rect(area.x + corner, area.y, middleWidth, thickness), span, alpha);
                DrawGradientRect(new Rect(area.x + corner, area.yMax - thickness, middleWidth, thickness), span, alpha);
                DrawGradientRect(new Rect(area.x, area.y + corner, thickness, middleHeight), span, alpha);
                DrawGradientRect(new Rect(area.xMax - thickness, area.y + corner, thickness, middleHeight), span, alpha);
                return;
            }
            DrawGradientRect(new Rect(area.x + corner, area.y, middleWidth, area.height), span, alpha);
            DrawGradientRect(new Rect(area.x, area.y + corner, corner, middleHeight), span, alpha);
            DrawGradientRect(new Rect(area.xMax - corner, area.y + corner, corner, middleHeight), span, alpha);
        }

        private void DrawGradientCorner(Texture2D texture, Rect area, Rect span, int cornerPixels, int column, int row, float alpha)
        {
            SetSlices(area, cornerPixels, texture.width);
            var target = new Rect(sliceX[column], sliceY[row], sliceX[column + 1] - sliceX[column], sliceY[row + 1] - sliceY[row]);
            if (target.width <= 0f || target.height <= 0f) return;
            var coordinates = new Rect(sliceU[column], sliceV[row + 1], sliceU[column + 1] - sliceU[column], sliceV[row] - sliceV[row + 1]);
            Color previous = Tint(WithAlpha(GradientAt(span, target.center), alpha));
            GUI.DrawTextureWithTexCoords(target, texture, coordinates);
            GUI.color = previous;
        }

        internal static void DrawGradientRect(Rect target, Rect span, float alpha)
        {
            if (target.width <= 0f || target.height <= 0f) return;
            Color previous = Tint(new Color(1f, 1f, 1f, alpha));
            GradientDirection direction = PanelGradient.Direction;
            if (direction == GradientDirection.Vertical || (direction != GradientDirection.Horizontal && target.height > target.width))
            {
                float u = RelativeX(span, target.center.x);
                DrawVerticalEdge(target, PanelGradient.Position(u, RelativeY(span, target.yMin)), PanelGradient.Position(u, RelativeY(span, target.yMax)));
                GUI.color = previous;
                return;
            }
            int rows = direction == GradientDirection.Horizontal ? 1 : Mathf.Max(1, Mathf.CeilToInt(target.height / DiagonalRowHeight));
            float rowHeight = target.height / rows;
            for (int i = 0; i < rows; i++)
            {
                var strip = new Rect(target.x, target.y + rowHeight * i, target.width, rowHeight);
                float v = RelativeY(span, strip.center.y);
                DrawHorizontalEdge(strip, PanelGradient.Position(RelativeX(span, strip.xMin), v), PanelGradient.Position(RelativeX(span, strip.xMax), v));
            }
            GUI.color = previous;
        }

        private static Color GradientAt(Rect span, Vector2 point) => PanelGradient.SampleAt(RelativeX(span, point.x), RelativeY(span, point.y));

        private static float RelativeX(Rect span, float x) => span.width > 0f ? Mathf.Clamp01((x - span.x) / span.width) : 0f;

        private static float RelativeY(Rect span, float y) => span.height > 0f ? Mathf.Clamp01((y - span.y) / span.height) : 0f;

        private static void DrawHorizontalEdge(Rect area, float start, float end)
        {
            if (area.width <= 0f) return;
            GUI.DrawTextureWithTexCoords(area, PanelGradient.Horizontal, PanelGradient.HorizontalRange(start, end));
        }

        private static void DrawVerticalEdge(Rect area, float top, float bottom)
        {
            if (area.height <= 0f) return;
            GUI.DrawTextureWithTexCoords(area, PanelGradient.Vertical, PanelGradient.VerticalRange(top, bottom));
        }

        private float CornerUnits(int cornerPixels, Rect area) =>
            Mathf.Floor(Mathf.Min(cornerPixels, area.width * scale * 0.5f, area.height * scale * 0.5f)) / scale;

        private void DrawNineSlice(Texture2D texture, Rect area, int cornerPixels)
        {
            SetSlices(area, cornerPixels, texture.width);
            for (int row = 0; row < 3; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    var target = new Rect(sliceX[column], sliceY[row], sliceX[column + 1] - sliceX[column], sliceY[row + 1] - sliceY[row]);
                    if (target.width <= 0f || target.height <= 0f) continue;
                    var coordinates = new Rect(sliceU[column], sliceV[row + 1], sliceU[column + 1] - sliceU[column], sliceV[row] - sliceV[row + 1]);
                    GUI.DrawTextureWithTexCoords(target, texture, coordinates);
                }
            }
        }

        private void SetSlices(Rect area, int cornerPixels, int textureSize)
        {
            float corner = CornerUnits(cornerPixels, area);
            float uv = corner * scale / textureSize;
            Fill(sliceX, area.x, area.x + corner, area.xMax - corner, area.xMax);
            Fill(sliceY, area.y, area.y + corner, area.yMax - corner, area.yMax);
            Fill(sliceU, 0f, uv, 1f - uv, 1f);
            Fill(sliceV, 1f, 1f - uv, uv, 0f);
        }

        private static void Fill(float[] slices, float a, float b, float c, float d)
        {
            slices[0] = a;
            slices[1] = b;
            slices[2] = c;
            slices[3] = d;
        }

        private void DestroyTextures()
        {
            foreach (Texture2D? texture in new[] { fill, ring, shadow, button, field, buttonBody, fieldBody, controlRing, highlight, pill, disc, checkBody, checkRing, checkMark, frameHighlight, scrollFade, shimmer, tickBody, tickRing, tickMark })
                if (texture != null) UnityEngine.Object.Destroy(texture);
            fill = ring = shadow = button = field = buttonBody = fieldBody = controlRing = highlight = pill = disc = checkBody = checkRing = checkMark = frameHighlight = scrollFade = shimmer = tickBody = tickRing = tickMark = null;
        }

        public void Dispose() => DestroyTextures();
    }
}
