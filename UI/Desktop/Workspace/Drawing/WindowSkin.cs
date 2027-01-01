// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Styling;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal sealed partial class WindowSkin : IDisposable
    {
        internal const int ShadowBlur = 10;
        internal const float ShadowOffset = 3;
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
        private SkinSprite ring = null!, shadow = null!, frameHighlight = null!;
        private SkinSprite controlRing = null!, highlight = null!, pill = null!, disc = null!, ramp = null!, solid = null!;
        private SkinSprite check = null!, tick = null!, arrow = null!, sideArrow = null!;
        private SkinSprite bead = null!, brightness = null!;
        private SkinSprite[] icons = Array.Empty<SkinSprite>();
        private int revision = -1, tones = -1;
        private int frameCorner, shadowCorner, controlCorner, pillCorner, beadCorner, borderPixels, controlBorderPixels;
        private float scale = 1;

        internal void Ensure(Theme next, float uiScale)
        {
            if (atlas.Texture != null && ReferenceEquals(theme, next) && revision == next.SkinRevision && Mathf.Approximately(scale, uiScale) &&
                icons.Length == WindowIcons.Count)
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
            controlRing = Ring(size, controlBorderPixels, radius);
            highlight = Rounded(size, Color.white, Color.white, 0, radius);
            pillCorner = SkinMath.Px(PillRadius, scale);
            pill = Rounded(pillCorner * 2 + 2, Color.white, Color.white, 0, pillCorner);
            beadCorner = SkinMath.Px(BeadRadius, scale);
            bead = Rounded(beadCorner * 2 + 2, Color.white, Color.white, 0, beadCorner);
        }

        private void AddMarks()
        {
            int diameter = SkinMath.Px(DiscDiameter, scale);
            disc = Rounded(diameter, Color.white, Color.white, 0, diameter / 2);
            int size = SkinMath.Px(12, scale);
            int radius = SkinMath.Px(3, scale);
            check = Rounded(size, Color.white, Color.white, 0, radius);
            tick = atlas.Add(size, size, Textures.TickPixels(size));
            solid = Rounded(2, Color.white, Color.white, 0, 0);
            int length = Math.Max(2, SkinMath.Px(FadeLength, scale));
            ramp = atlas.Add(1, length, Textures.RampPixels(length));
            arrow = atlas.Add(ArrowLength, ArrowDepth, Textures.TrianglePixels(ArrowLength, ArrowDepth, true));
            sideArrow = atlas.Add(ArrowDepth, ArrowLength, Textures.RightTrianglePixels(ArrowDepth, ArrowLength));
            brightness = atlas.Add(2, 1, Textures.BrightnessPixels());
        }

        private void AddIcons()
        {
            int size = SkinMath.Px(IconSize, scale);
            var masks = WindowIcons.Masks(size);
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

        internal void DrawIcon(int index, Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint || index >= icons.Length) return;
            using var scope = batch.Open();
            Color tint = GUI.color * color;
            batch.Add(atlas, icons[index], area, Whole, tint, tint);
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

        internal void DrawFrame(Rect area, Texture? pane = null, float? least = null)
        {
            if (Event.current.type == EventType.Repaint) DrawSurface(area, pane, pane != null ? 0 : least ?? Floating);
        }

        internal void DrawMenu(Rect area, Texture? pane)
        {
            if (Event.current.type == EventType.Repaint) DrawSurface(area, pane, pane != null ? 0 : Covering);
        }

        internal void DrawControl(Rect area, bool isField, float highlightAlpha)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            Color tint = GUI.color;
            var key = new StampKey(isField ? StampShape.Field : StampShape.Button, area.size, tint, highlightAlpha);
            if (Stamped(key, area.position)) return;
            DrawBody(area, isField, highlightAlpha, tint);
            Keep(key);
        }

        internal void DrawFocusRing(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            DrawNineSlice(controlRing, area, controlCorner, GUI.color * theme!.Accent);
        }

        internal void DrawPill(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            Color tint = GUI.color * color;
            var key = new StampKey(StampShape.Pill, area.size, tint);
            if (Stamped(key, area.position)) return;
            Color foot = WithAlpha(tint, tint.a * theme!.AccentPresence);
            DrawSlope(pill, area, pillCorner, Lighter(foot, PillLift), foot);
            Keep(key);
        }

        internal void DrawMark(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            DrawSprite(check, area, color);
            DrawSprite(tick, area, Ink(color));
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

        internal void DrawAccentLine(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            DrawSolid(area, theme!.Edge);
        }

        private Color Ink(Color back) => NeedsDarkInk(theme!.Text, back) ? DarkInk : theme.Text;

        private void DrawShadow(Rect area, float strength, float offset)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            var spread = new Rect(area.x - ShadowBlur, area.y - ShadowBlur + offset, area.width + ShadowBlur * 2, area.height + ShadowBlur * 2);
            Color tint = GUI.color * new Color(1, 1, 1, Theme.Shadow * (theme!.Glass ? 0.36f : 1) * strength);
            var key = new StampKey(StampShape.Shadow, spread.size, tint);
            if (Stamped(key, spread.position)) return;
            DrawNineSlice(shadow, spread, shadowCorner, tint);
            Keep(key);
        }

        private void DrawNineSlice(SkinSprite sprite, Rect area, int cornerPixels, Color tint)
        {
            SetSlices(area, cornerPixels, sprite.Width);
            for (int row = 0; row < 3; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    var target = new Rect(sliceX[column], sliceY[row], sliceX[column + 1] - sliceX[column], sliceY[row + 1] - sliceY[row]);
                    if (target.width <= 0 || target.height <= 0) continue;
                    var coordinates = new Rect(sliceU[column], sliceV[row + 1], sliceU[column + 1] - sliceU[column], sliceV[row] - sliceV[row + 1]);
                    batch.Add(atlas, sprite, target, coordinates, tint, tint);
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
