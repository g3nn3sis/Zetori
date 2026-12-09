// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI
{
    internal sealed class PanelSkin : IDisposable
    {
        private const int CornerRadius = 12;
        private const int BorderThickness = 2;
        private const int ShadowBlur = 10;
        private const float ShadowOffset = 3f;
        private const float ShadowAlpha = 0.5f;
        private const int ControlCorner = 5;
        private const int ControlBorder = 1;
        private const int PillRadius = 8;
        private const int DiscDiameter = 18;
        private const byte BackgroundShade = 10;

        private static readonly Color32 ButtonColor = new Color32(20, 5, 8, 190);
        private static readonly Color32 FieldColor = new Color32(20, 20, 20, 230);

        private readonly float[] sliceX = new float[4];
        private readonly float[] sliceY = new float[4];
        private readonly float[] sliceU = new float[4];
        private readonly float[] sliceV = new float[4];
        private float scale;
        private float opacity;
        private Color32 accent;
        private Texture2D? fill, ring, shadow, button, field, highlight, pill, disc;
        private int frameCorner, shadowCorner, controlCorner, pillCorner, borderPixels;

        internal float Scale => scale;

        internal void Ensure(float uiScale, float panelOpacity, Color32 accentColor)
        {
            if (!Mathf.Approximately(uiScale, scale) || !Mathf.Approximately(panelOpacity, opacity) || !accent.Equals(accentColor)) DestroyTextures();
            scale = uiScale;
            opacity = panelOpacity;
            accent = accentColor;
            if (fill != null) return;
            frameCorner = Px(CornerRadius);
            borderPixels = Px(BorderThickness);
            int frameSize = frameCorner * 2 + 2;
            var background = new Color32(BackgroundShade, BackgroundShade, BackgroundShade, (byte)Mathf.RoundToInt(255f * opacity));
            fill = Textures.CreateTexture(frameSize, frameSize, background, background, 0, frameCorner);
            ring = Textures.CreateRing(frameSize, borderPixels, frameCorner);
            shadowCorner = Px(CornerRadius + ShadowBlur);
            shadow = Textures.CreateShadow(shadowCorner * 2 + 2, frameCorner, Px(ShadowBlur));
            controlCorner = Px(ControlCorner);
            int controlSize = controlCorner * 2 + 2;
            button = Textures.CreateTexture(controlSize, controlSize, ButtonColor, accent, Px(ControlBorder), controlCorner);
            field = Textures.CreateTexture(controlSize, controlSize, FieldColor, accent, Px(ControlBorder), controlCorner);
            highlight = Textures.CreateTexture(controlSize, controlSize, Color.white, Color.white, 0, controlCorner);
            pillCorner = Px(PillRadius);
            int pillSize = pillCorner * 2 + 2;
            pill = Textures.CreateTexture(pillSize, pillSize, Color.white, Color.white, 0, pillCorner);
            disc = Textures.CreateDisc(Px(DiscDiameter));
        }

        private int Px(float units) => Mathf.Max(1, Mathf.RoundToInt(units * scale));

        internal void DrawShadow(Rect area, float strength)
        {
            if (Event.current.type != EventType.Repaint) return;
            var spread = new Rect(area.x - ShadowBlur, area.y - ShadowBlur + ShadowOffset, area.width + ShadowBlur * 2f, area.height + ShadowBlur * 2f);
            Color previous = Tint(new Color(1f, 1f, 1f, ShadowAlpha * strength));
            DrawNineSlice(shadow!, spread, shadowCorner);
            GUI.color = previous;
        }

        internal void DrawFrame(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            DrawNineSlice(fill!, area, frameCorner);
            if (PanelGradient.Active)
            {
                DrawGradientBorder(area);
                return;
            }
            Color previous = Tint(accent);
            DrawNineSlice(ring!, area, frameCorner);
            GUI.color = previous;
        }

        internal void DrawControl(Rect area, bool isField, float highlightAlpha)
        {
            if (Event.current.type != EventType.Repaint) return;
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

        internal void DrawDisc(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = Tint(color);
            GUI.DrawTexture(area, disc);
            GUI.color = previous;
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
            float start = PanelGradient.HorizontalCoordinate(0f);
            GUI.DrawTextureWithTexCoords(area, PanelGradient.Horizontal, new Rect(start, 0f, PanelGradient.HorizontalCoordinate(1f) - start, 1f));
        }

        internal static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        internal static Color Tint(Color color)
        {
            Color previous = GUI.color;
            GUI.color = previous * color;
            return previous;
        }

        private void DrawGradientBorder(Rect area)
        {
            float corner = CornerUnits(frameCorner, area);
            float border = borderPixels / scale;
            float u = corner / area.width;
            float v = corner / area.height;
            DrawRingCorner(area, 0, 0);
            DrawRingCorner(area, 2, 0);
            DrawRingCorner(area, 0, 2);
            DrawRingCorner(area, 2, 2);
            DrawHorizontalEdge(new Rect(area.x + corner, area.y, area.width - corner * 2f, border), PanelGradient.Position(u, 0f), PanelGradient.Position(1f - u, 0f));
            DrawHorizontalEdge(new Rect(area.x + corner, area.yMax - border, area.width - corner * 2f, border), PanelGradient.Position(u, 1f), PanelGradient.Position(1f - u, 1f));
            DrawVerticalEdge(new Rect(area.x, area.y + corner, border, area.height - corner * 2f), PanelGradient.Position(0f, v), PanelGradient.Position(0f, 1f - v));
            DrawVerticalEdge(new Rect(area.xMax - border, area.y + corner, border, area.height - corner * 2f), PanelGradient.Position(1f, v), PanelGradient.Position(1f, 1f - v));
        }

        private void DrawRingCorner(Rect area, int column, int row)
        {
            SetSlices(area, frameCorner, ring!.width);
            var target = new Rect(sliceX[column], sliceY[row], sliceX[column + 1] - sliceX[column], sliceY[row + 1] - sliceY[row]);
            var coordinates = new Rect(sliceU[column], sliceV[row + 1], sliceU[column + 1] - sliceU[column], sliceV[row] - sliceV[row + 1]);
            float u = (target.center.x - area.x) / area.width;
            float v = (target.center.y - area.y) / area.height;
            Color previous = Tint(PanelGradient.Sample(PanelGradient.Position(u, v)));
            GUI.DrawTextureWithTexCoords(target, ring, coordinates);
            GUI.color = previous;
        }

        private static void DrawHorizontalEdge(Rect area, float start, float end)
        {
            if (area.width <= 0f) return;
            float from = PanelGradient.HorizontalCoordinate(start);
            GUI.DrawTextureWithTexCoords(area, PanelGradient.Horizontal, new Rect(from, 0f, PanelGradient.HorizontalCoordinate(end) - from, 1f));
        }

        private static void DrawVerticalEdge(Rect area, float top, float bottom)
        {
            if (area.height <= 0f) return;
            float from = PanelGradient.VerticalCoordinate(bottom);
            GUI.DrawTextureWithTexCoords(area, PanelGradient.Vertical, new Rect(0f, from, 1f, PanelGradient.VerticalCoordinate(top) - from));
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
            foreach (Texture2D? texture in new[] { fill, ring, shadow, button, field, highlight, pill, disc })
                if (texture != null) UnityEngine.Object.Destroy(texture);
            fill = ring = shadow = button = field = highlight = pill = disc = null;
        }

        public void Dispose() => DestroyTextures();
    }
}
