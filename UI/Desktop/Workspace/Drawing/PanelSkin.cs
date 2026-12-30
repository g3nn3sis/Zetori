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
        private const int FrostSlices = 8;
        internal const float IconSize = 14;
        private const int ArrowLength = 32, ArrowDepth = 20;
        private static readonly Rect Whole = new(0, 0, 1, 1), Flipped = new(0, 1, 1, -1), Middle = new(0.5f, 0.5f, 0, 0);

        private const int MostStamps = 1024;
        private readonly Dictionary<StampKey, BatchQuad[]> stamps = new();
        private readonly QuadBatch batch = new();
        private readonly float[] sliceX = new float[4];
        private readonly float[] sliceY = new float[4];
        private readonly float[] sliceU = new float[4];
        private readonly float[] sliceV = new float[4];
        private SkinAtlas atlas = new();
        private Theme? theme;
        private SkinSprite fill = null!, ring = null!, shadow = null!, frameHighlight = null!, button = null!, field = null!, buttonBody = null!, fieldBody = null!;
        private SkinSprite controlRing = null!, highlight = null!, pill = null!, disc = null!, ramp = null!, solid = null!;
        private SkinSprite check = null!, outline = null!, tick = null!, arrow = null!, sideArrow = null!;
        private SkinSprite shine = null!, brightness = null!;
        private SkinSprite[] icons = Array.Empty<SkinSprite>();
        private int revision = -1, tones = -1;
        private int frameCorner, shadowCorner, controlCorner, pillCorner, borderPixels, controlBorderPixels;
        private float scale = 1;

        internal void Ensure(Theme next, float uiScale)
        {
            if (atlas.Texture != null && ReferenceEquals(theme, next) && revision == next.SkinRevision && Mathf.Approximately(scale, uiScale) &&
                icons.Length == PanelIcons.Count)
            {
                if (tones == next.Revision) return;
                tones = next.Revision;
                stamps.Clear();
                return;
            }
            Release();
            theme = next;
            revision = next.SkinRevision;
            tones = next.Revision;
            scale = uiScale;
            AddFrame(next);
            AddControls(next);
            AddMarks();
            AddEffects(next);
            AddIcons();
            atlas.Build();
        }

        private void AddFrame(Theme next)
        {
            int radius = Mathf.RoundToInt(next.CornerRadius * scale);
            borderPixels = SkinMath.Px(next.Border, scale);
            frameCorner = SkinMath.FrameCorner(next.CornerRadius, scale, borderPixels);
            int size = frameCorner * 2 + 2;
            fill = Rounded(size, next.PanelColor, next.PanelColor, 0, radius);
            ring = Ring(size, borderPixels, radius);
            frameHighlight = Rounded(size, Color.white, Color.white, 0, radius);
            int blur = SkinMath.Px(ShadowBlur, scale);
            shadowCorner = frameCorner + blur;
            size = shadowCorner * 2 + 2;
            shadow = atlas.Add(size, size, Textures.ShadowPixels(size, radius, blur));
        }

        private void AddControls(Theme next)
        {
            int radius = Mathf.RoundToInt(next.ControlRadius * scale);
            controlBorderPixels = SkinMath.Px(ControlBorder, scale);
            controlCorner = SkinMath.FrameCorner(next.ControlRadius, scale, controlBorderPixels);
            int size = controlCorner * 2 + 2;
            button = Rounded(size, next.Button, next.Outline, controlBorderPixels, radius);
            field = Rounded(size, next.Field, next.Outline, controlBorderPixels, radius);
            buttonBody = Rounded(size, next.Button, next.Button, 0, radius);
            fieldBody = Rounded(size, next.Field, next.Field, 0, radius);
            controlRing = Ring(size, controlBorderPixels, radius);
            highlight = Rounded(size, Color.white, Color.white, 0, radius);
            pillCorner = SkinMath.Px(PillRadius, scale);
            pill = Rounded(pillCorner * 2 + 2, Color.white, Color.white, 0, pillCorner);
        }

        private void AddMarks()
        {
            int diameter = SkinMath.Px(DiscDiameter, scale);
            disc = Rounded(diameter, Color.white, Color.white, 0, diameter / 2);
            int size = SkinMath.Px(12, scale);
            int radius = SkinMath.Px(3, scale);
            check = Rounded(size, Color.white, Color.white, 0, radius);
            outline = Ring(size, controlBorderPixels, radius);
            tick = atlas.Add(size, size, Textures.TickPixels(size));
            solid = Rounded(2, Color.white, Color.white, 0, 0);
            int length = Math.Max(2, SkinMath.Px(FadeLength, scale));
            ramp = atlas.Add(1, length, Textures.RampPixels(length));
            arrow = atlas.Add(ArrowLength, ArrowDepth, Textures.TrianglePixels(ArrowLength, ArrowDepth, true));
            sideArrow = atlas.Add(ArrowDepth, ArrowLength, Textures.RightTrianglePixels(ArrowDepth, ArrowLength));
            brightness = atlas.Add(2, 1, Textures.BrightnessPixels());
            shine = atlas.Add(Textures.ShimmerLength, 1, Textures.ShimmerPixels());
        }

        private void AddIcons()
        {
            int size = SkinMath.Px(IconSize, scale);
            var masks = PanelIcons.Masks(size);
            icons = new SkinSprite[masks.Count];
            for (int i = 0; i < icons.Length; i++) icons[i] = atlas.Add(size, size, masks[i]);
        }

        private SkinSprite Rounded(int size, Color32 body, Color32 border, int thickness, int radius) => atlas.Add(size, size,
            Textures.RoundedPixels(size, size, (body.r, body.g, body.b, body.a), (border.r, border.g, border.b, border.a), thickness, radius));

        private SkinSprite Ring(int size, int thickness, int radius) =>
            Rounded(size, new Color32(255, 255, 255, 0), new Color32(255, 255, 255, 255), thickness, radius);

        internal QuadBatch.Scope Together() => batch.Open();

        internal void Settle() => batch.Flush();

        internal bool Moving { get; set; }

        private bool Aligned => Mathf.Approximately(batch.Scale.x, scale) && Mathf.Approximately(batch.Scale.y, scale);

        private bool Stamped(in StampKey key, Vector2 origin)
        {
            if (Moving || !Aligned) return false;
            if (stamps.TryGetValue(key, out BatchQuad[] quads))
            {
                batch.Stamp(atlas.Texture!, quads, origin);
                return true;
            }
            batch.Record(origin);
            return false;
        }

        private void Keep(in StampKey key)
        {
            if (!batch.EndRecord(out BatchQuad[] quads)) return;
            if (stamps.Count >= MostStamps) stamps.Clear();
            stamps[key] = quads;
        }

        internal void DrawIcon(int index, Rect area, Color from, Color to)
        {
            if (Event.current.type != EventType.Repaint || index >= icons.Length) return;
            using var scope = batch.Open();
            Color tint = GUI.color;
            batch.Add(atlas, icons[index], area, Whole, tint * from, tint * to);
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

        internal void DrawFrame(Rect area, float headerHeight, float lift, Texture? pane = null, Vector2? pointer = null, float? least = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (theme!.Gloss)
            {
                DrawGlossFrame(area, pane, pane != null ? 0 : least ?? Floating);
                return;
            }
            using var scope = batch.Open();
            bool glass = pane != null;
            float corner = SkinMath.CornerUnits(frameCorner, area.width, area.height, scale);
            if (glass) DrawRounded(area, pane!, Color.white, corner, corner);
            Color tint = GUI.color;
            var body = new StampKey(StampShape.FrameBody, area.size, tint);
            if (!Stamped(body, area.position))
            {
                DrawNineSlice(fill, area, frameCorner, tint);
                Keep(body);
            }
            DrawAmbient(area, corner);
            lift = Mathf.Clamp01(lift);
            if (pointer is { } position) DrawSpotlight(area, position, theme!.Spotlight * lift);
            DrawTrim(area, headerHeight, lift, corner, glass, tint);
            if (glass) DrawGlass(area, corner);
            DrawBeam(area, corner);
        }

        private void DrawTrim(Rect area, float headerHeight, float lift, float corner, bool glass, Color tint)
        {
            float border = Mathf.Lerp(BorderRestAlpha, 1, lift) * (glass ? 1 - GlassBorderFade * theme!.GlassShine : 1);
            var trim = new StampKey(StampShape.FrameTrim, area.size, tint, lift, border + (glass ? headerHeight : -headerHeight));
            bool still = !theme!.Cycles;
            if (still && Stamped(trim, area.position)) return;
            DrawHeaderBand(area, headerHeight, HeaderBandAlpha + HeaderBandLiftAlpha * lift);
            if (!glass) DrawSolid(new Rect(area.x + corner, area.y + borderPixels / scale, area.width - corner * 2, 1), new Color(1, 1, 1, theme.Glass ? 0.28f : 0.07f));
            DrawBorder(area, border);
            if (still) Keep(trim);
        }

        internal void DrawMenu(Rect area, Texture? pane)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            if (theme!.Gloss)
            {
                DrawGlossFrame(area, pane, pane != null ? 0 : Covering);
                return;
            }
            float corner = SkinMath.CornerUnits(frameCorner, area.width, area.height, scale);
            if (pane != null) DrawRounded(area, pane, Color.white, corner, corner);
            else DrawNineSlice(frameHighlight, area, frameCorner, GUI.color * WithAlpha(theme!.PanelColor, 1));
            DrawNineSlice(fill, area, frameCorner, GUI.color);
            DrawBorder(area, 1);
            if (pane != null) DrawGlass(area, corner);
        }

        internal void DrawControl(Rect area, bool isField, float highlightAlpha)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            Color tint = GUI.color;
            var key = new StampKey(isField ? StampShape.Field : StampShape.Button, area.size, tint, highlightAlpha);
            bool still = !theme!.Cycles;
            if (still && Stamped(key, area.position)) return;
            if (theme.Gloss) DrawGlossControl(area, isField, highlightAlpha, tint);
            else if (theme.Gradient)
            {
                DrawNineSlice(isField ? fieldBody : buttonBody, area, controlCorner, tint);
                DrawGradientShape(controlRing, area, controlCorner, controlBorderPixels / scale, tint);
                if (highlightAlpha > 0) DrawGradientShape(highlight, area, controlCorner, 0, tint * new Color(1, 1, 1, highlightAlpha));
            }
            else
            {
                DrawNineSlice(isField ? field : button, area, controlCorner, tint);
                if (highlightAlpha > 0) DrawNineSlice(highlight, area, controlCorner, tint * WithAlpha(theme.Accent, highlightAlpha));
            }
            if (still) Keep(key);
        }

        internal void DrawControlSheen(Rect area, float alpha)
        {
            if (Event.current.type != EventType.Repaint || alpha <= 0 || theme!.Gloss) return;
            using var scope = batch.Open();
            Color tint = GUI.color * new Color(1, 1, 1, alpha);
            var key = new StampKey(StampShape.Sheen, area.size, tint);
            if (Stamped(key, area.position)) return;
            DrawNineSlice(highlight, area, controlCorner, tint, area.y + area.height * 0.5f);
            Keep(key);
        }

        internal void DrawFocusRing(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            if (theme!.Gradient) DrawGradientShape(controlRing, area, controlCorner, controlBorderPixels / scale, GUI.color);
            else DrawNineSlice(controlRing, area, controlCorner, GUI.color * theme.Accent);
        }

        internal void DrawPill(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            Color tint = GUI.color * color;
            var key = new StampKey(StampShape.Pill, area.size, tint);
            if (Stamped(key, area.position)) return;
            if (theme!.Gloss) DrawGlossPill(area, tint);
            else DrawNineSlice(pill, area, pillCorner, tint);
            Keep(key);
        }

        internal void DrawAccentPill(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            if (theme!.Gradient) DrawGradientShape(pill, area, pillCorner, 0, GUI.color);
            else DrawNineSlice(pill, area, pillCorner, GUI.color * theme.Accent);
        }

        internal void DrawMark(Rect area, bool selected, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            DrawSprite(selected ? check : outline, area, selected ? color : WithAlpha(theme!.Text, 0.45f));
            if (selected) DrawSprite(tick, area, Ink(color));
        }

        internal void DrawDisc(Rect area, Color color) => DrawSprite(disc, area, color);

        internal void DrawArrow(Rect area, bool sideways, bool flipped)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            Color tint = GUI.color * theme!.Text;
            batch.Add(atlas, sideways ? sideArrow : arrow, area, flipped ? Flipped : Whole, tint, tint);
        }

        internal void DrawSolid(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint || area.width <= 0 || area.height <= 0) return;
            using var scope = batch.Open();
            Color tint = GUI.color * color;
            batch.Add(atlas, solid, area, Middle, tint, tint);
        }

        private void DrawSprite(SkinSprite sprite, Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            Color tint = GUI.color * color;
            batch.Add(atlas, sprite, area, Whole, tint, tint);
        }

        internal void DrawFade(Rect area, bool atTop, Color color)
        {
            if (Event.current.type != EventType.Repaint || area.width <= 0 || area.height <= 0) return;
            using var scope = batch.Open();
            Color tint = GUI.color * color;
            batch.Add(atlas, ramp, area, atTop ? Flipped : Whole, tint, tint);
        }

        internal void DrawFrostFade(Rect area, bool atTop, Texture frost, Vector2 whole)
        {
            if (Event.current.type != EventType.Repaint || area.width <= 0 || area.height <= 0) return;
            batch.Flush();
            Color outer = GUI.color;
            float slice = area.height / FrostSlices;
            for (int i = 0; i < FrostSlices; i++)
            {
                float y = area.y + slice * i, level = (i + 0.5f) / FrostSlices;
                GUI.color = WithAlpha(outer, outer.a * (atTop ? 1 - level : level));
                GUI.DrawTextureWithTexCoords(new Rect(area.x, y, area.width, slice), frost, new Rect(area.x / whole.x, 1 - (y + slice) / whole.y, area.width / whole.x, slice / whole.y));
            }
            GUI.color = outer;
        }

        internal void DrawBrightness(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            DrawSolid(area, Color.black);
            Color tint = GUI.color * color;
            batch.Add(atlas, brightness, area, new Rect(0.25f, 0, 0.5f, 1), tint, tint);
        }

        internal void DrawShimmer(Rect area, float phase)
        {
            const float width = 24;
            if (Event.current.type != EventType.Repaint) return;
            float x = (area.width + width) * phase - width;
            float start = Mathf.Max(0, x);
            float span = Mathf.Min(area.width, x + width) - start;
            if (span <= 0) return;
            using var scope = batch.Open();
            Color tint = GUI.color * new Color(1, 1, 1, 0.18f);
            batch.Add(atlas, shine, new Rect(area.x + start, area.y, span, area.height), new Rect((start - x) / width, 0, span / width, 1), tint, tint);
        }

        internal void DrawAccentLine(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            if (theme!.Gradient) DrawGradient(area, 0, 1, GUI.color);
            else DrawSolid(area, theme.Outline);
        }

        private Color Ink(Color back) => NeedsDarkInk(theme!.Text, back) ? DarkInk : theme.Text;

        private Color Accent(float t) => theme!.Sample(t);

        private void DrawShadow(Rect area, float strength, float offset)
        {
            if (Event.current.type != EventType.Repaint || theme!.Shadow <= 0) return;
            using var scope = batch.Open();
            var spread = new Rect(area.x - ShadowBlur, area.y - ShadowBlur + offset, area.width + ShadowBlur * 2, area.height + ShadowBlur * 2);
            Color tint = GUI.color * new Color(1, 1, 1, theme.Shadow * (theme.Glass ? 0.36f : 1) * strength);
            var key = new StampKey(StampShape.Shadow, spread.size, tint);
            if (Stamped(key, spread.position)) return;
            DrawNineSlice(shadow, spread, shadowCorner, tint);
            Keep(key);
        }

        private void DrawBorder(Rect area, float alpha)
        {
            Color tint = GUI.color;
            if (theme!.Gradient) DrawGradientShape(ring, area, frameCorner, borderPixels / scale, tint * new Color(1, 1, 1, theme.Glass ? alpha : 1));
            else if (theme.Gloss) DrawGlossEdge(ring, area, frameCorner, tint);
            else DrawNineSlice(ring, area, frameCorner, tint * WithAlpha(theme.Accent, theme.Accent.a * alpha));
        }

        private void DrawHeaderBand(Rect frame, float height, float alpha)
        {
            Color tint = Accent(0.5f);
            DrawNineSlice(frameHighlight, frame, frameCorner, GUI.color * WithAlpha(tint, tint.a * alpha), frame.y + height);
        }

        private void DrawGradientShape(SkinSprite sprite, Rect area, int cornerPixels, float thickness, Color tint)
        {
            if (area.width <= 0 || area.height <= 0) return;
            SetSlices(area, cornerPixels, sprite.Width);
            for (int row = 0; row <= 2; row += 2)
                for (int column = 0; column <= 2; column += 2)
                    DrawGradientCorner(sprite, area, column, row, tint);
            float left = sliceX[0], top = sliceY[0], right = sliceX[3], bottom = sliceY[3];
            float middleWidth = sliceX[2] - sliceX[1];
            float middleHeight = sliceY[2] - sliceY[1];
            float from = (sliceX[1] - left) / area.width, to = 1 - from;
            Color first = tint * Accent(0), last = tint * Accent(1);
            if (thickness > 0)
            {
                DrawGradient(new Rect(sliceX[1], top, middleWidth, thickness), from, to, tint);
                DrawGradient(new Rect(sliceX[1], bottom - thickness, middleWidth, thickness), from, to, tint);
                batch.Add(atlas, solid, new Rect(left, sliceY[1], thickness, middleHeight), Middle, first, first);
                batch.Add(atlas, solid, new Rect(right - thickness, sliceY[1], thickness, middleHeight), Middle, last, last);
                return;
            }
            DrawGradient(new Rect(sliceX[1], top, middleWidth, bottom - top), from, to, tint);
            batch.Add(atlas, solid, new Rect(left, sliceY[1], sliceX[1] - left, middleHeight), Middle, first, first);
            batch.Add(atlas, solid, new Rect(sliceX[2], sliceY[1], right - sliceX[2], middleHeight), Middle, last, last);
        }

        private void DrawGradient(Rect target, float from, float to, Color tint) => DrawGradient(solid, target, Middle, from, to, tint);

        private void DrawGradient(SkinSprite sprite, Rect target, Rect source, float from, float to, Color tint)
        {
            if (target.width <= 0 || target.height <= 0) return;
            float start = from, x = target.xMin;
            Color before = tint * Accent(from);
            while (start < to)
            {
                float end = Mathf.Min(to, theme!.NextTurn(start));
                float next = end >= to ? target.xMax : batch.AlignX(Mathf.Lerp(target.xMin, target.xMax, (end - from) / (to - from)));
                Color after = tint * Accent(end);
                batch.Add(atlas, sprite, new Rect(x, target.y, next - x, target.height), source, before, after);
                (start, before, x) = (end, after, next);
            }
        }

        private void DrawGradientCorner(SkinSprite sprite, Rect area, int column, int row, Color tint)
        {
            var target = new Rect(sliceX[column], sliceY[row], sliceX[column + 1] - sliceX[column], sliceY[row + 1] - sliceY[row]);
            if (target.width <= 0 || target.height <= 0) return;
            var coordinates = new Rect(sliceU[column], sliceV[row + 1], sliceU[column + 1] - sliceU[column], sliceV[row] - sliceV[row + 1]);
            Color color = tint * Accent(area.width > 0 ? Mathf.Clamp01((target.center.x - area.x) / area.width) : 0);
            batch.Add(atlas, sprite, target, coordinates, color, color);
        }

        private void DrawNineSlice(SkinSprite sprite, Rect area, int cornerPixels, Color tint, float floor = float.PositiveInfinity)
        {
            SetSlices(area, cornerPixels, sprite.Width);
            for (int row = 0; row < 3; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    var target = new Rect(sliceX[column], sliceY[row], sliceX[column + 1] - sliceX[column], sliceY[row + 1] - sliceY[row]);
                    if (target.width <= 0 || target.height <= 0 || target.y >= floor) continue;
                    var coordinates = new Rect(sliceU[column], sliceV[row + 1], sliceU[column + 1] - sliceU[column], sliceV[row] - sliceV[row + 1]);
                    batch.Add(atlas, sprite, target, coordinates, tint, tint, floor);
                }
            }
        }

        private void SetSlices(Rect area, int cornerPixels, int textureSize)
        {
            float corner = SkinMath.CornerUnits(cornerPixels, area.width, area.height, scale);
            float uv = corner * scale / textureSize;
            SkinMath.Slice(sliceX, area.x, area.width, corner, batch.Scale.x);
            SkinMath.Slice(sliceY, area.y, area.height, corner, batch.Scale.y);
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

        private void Release()
        {
            atlas.Dispose();
            atlas = new SkinAtlas();
            stamps.Clear();
            ReleaseEffects();
            revision = -1;
        }

        public void Dispose()
        {
            Release();
            batch.Dispose();
            theme = null;
        }
    }
}
