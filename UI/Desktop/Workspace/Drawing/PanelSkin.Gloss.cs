// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal sealed partial class PanelSkin
    {
        private const float FrameLift = 0.075f, ButtonLift = 0.2f, PillLift = 0.3f;
        private const float EdgeLight = 0.24f, EdgeShade = 0.55f;
        private const float HoverLight = 0.3f, PressedDepth = 0.1f;
        private const float SheenLight = 0.13f, SheenWidth = 0.95f, SheenHeight = 0.9f;
        private const float SelectionInk = 0.25f, SelectionTop = 0.24f, SelectionFoot = 0.13f, SelectionEdge = 0.34f;
        private const float RailShade = 0.22f, LeastFloating = 0.55f, LeastCovering = 0.8f;
        private const float BeadRadius = 2.5f;

        private const int ShadeLength = 64;
        private Texture2D? shade, towardsRight, towardsLeft;
        private SkinSprite bead = null!;
        private int beadCorner;

        private void AddBead()
        {
            beadCorner = SkinMath.Px(BeadRadius, scale);
            bead = Rounded(beadCorner * 2 + 2, Color.white, Color.white, 0, beadCorner);
        }

        internal float Floating => Mathf.Lerp(LeastFloating, 1, theme!.Opacity);

        internal float Covering => Mathf.Lerp(LeastCovering, 1, theme!.Opacity);

        internal Rect Snapped(Rect area)
        {
            using var scope = batch.Open();
            Vector2 units = batch.Scale;
            return new Rect(batch.AlignX(area.x), batch.AlignY(area.y), Mathf.Round(area.width * units.x) / units.x, Mathf.Round(area.height * units.y) / units.y);
        }

        internal void DrawChosen(Rect area, float amount)
        {
            if (Event.current.type != EventType.Repaint || amount <= 0) return;
            using var scope = batch.Open();
            Color tint = GUI.color * new Color(1, 1, 1, amount * theme!.AccentPresence);
            DrawControlGlow(area, amount, theme.Accent);
            DrawSlope(highlight, area, controlCorner, tint * Lighter(theme.Accent, PillLift), tint * theme.Accent);
            DrawSlope(controlRing, area, controlCorner, tint * new Color(1, 1, 1, EdgeLight + theme.Shine * EdgeLight), tint * new Color(1, 1, 1, 0));
        }

        internal void DrawSelection(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            Color tint = GUI.color, ink = Color.Lerp(theme!.Accent, theme.Text, SelectionInk);
            DrawSlope(highlight, area, controlCorner, tint * WithAlpha(ink, SelectionTop), tint * WithAlpha(ink, SelectionFoot));
            DrawSlope(controlRing, area, controlCorner, tint * WithAlpha(ink, SelectionEdge), tint * WithAlpha(ink, SelectionEdge * EdgeShade));
        }

        internal Texture2D ShadeTexture => shade != null ? shade : shade = Textures.Build(1, ShadeLength, ShadePixels());

        private static (byte, byte, byte, byte)[] ShadePixels()
        {
            var pixels = new (byte, byte, byte, byte)[ShadeLength];
            for (int i = 0; i < pixels.Length; i++)
            {
                float up = i / (float)(ShadeLength - 1);
                pixels[i] = (8, 9, 13, (byte)Math.Round(245 * Math.Pow(1 - up, 1.6)));
            }
            return pixels;
        }

        internal Texture2D FadeTexture(bool leftwards)
        {
            if (leftwards) return towardsLeft != null ? towardsLeft : towardsLeft = Textures.Build(ShadeLength, 1, FadePixels(true));
            return towardsRight != null ? towardsRight : towardsRight = Textures.Build(ShadeLength, 1, FadePixels(false));
        }

        private static (byte, byte, byte, byte)[] FadePixels(bool leftwards)
        {
            var pixels = new (byte, byte, byte, byte)[ShadeLength];
            for (int i = 0; i < pixels.Length; i++)
            {
                float along = i / (float)(ShadeLength - 1);
                pixels[i] = (255, 255, 255, (byte)Math.Round(255 * Math.Pow(leftwards ? along : 1 - along, 1.3)));
            }
            return pixels;
        }

        internal void DrawPlate(Rect area, Color top, Color bottom)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            DrawSlope(frameHighlight, area, frameCorner, GUI.color * top, GUI.color * bottom);
        }

        internal void DrawTile(Rect area, float level, float chosen)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            Color ink = theme!.Text;
            float rest = Mathf.Lerp(0.04f, 0.15f, chosen);
            DrawSlope(frameHighlight, area, frameCorner, GUI.color * WithAlpha(ink, rest + 0.04f * level + 0.03f * theme.Shine), GUI.color * WithAlpha(ink, rest * 0.6f + 0.04f * level));
            DrawNineSlice(ring, area, frameCorner, GUI.color * Color.Lerp(theme.Edge, theme.Accent, chosen));
        }

        internal void DrawWash(Rect area, float alpha)
        {
            if (Event.current.type != EventType.Repaint || alpha <= 0) return;
            using var scope = batch.Open();
            DrawNineSlice(highlight, area, controlCorner, GUI.color * WithAlpha(theme!.Text, alpha));
        }

        internal void DrawTrack(Rect area, float share, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            Color trough = theme!.Bright ? new Color(0, 0, 0, RailShade) : WithAlpha(theme.Field, theme.Presence);
            DrawNineSlice(bead, area, beadCorner, GUI.color * trough);
            var filled = new Rect(area.x, area.y, area.width * Mathf.Clamp01(share), area.height);
            if (filled.width >= area.height) DrawSlope(bead, filled, beadCorner, GUI.color * Lighter(color, PillLift), GUI.color * color);
        }

        internal void DrawBead(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            DrawNineSlice(bead, area, beadCorner, GUI.color * color);
        }

        internal void DrawSwatch(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            DrawNineSlice(highlight, area, controlCorner, GUI.color * WithAlpha(color, 1));
            DrawNineSlice(controlRing, area, controlCorner, GUI.color * theme!.Edge);
        }

        internal Color Contrast(Color back) => NeedsDarkInk(Color.white, back) ? DarkInk : Color.white;

        private void DrawGlossFrame(Rect area, Texture? pane, float least)
        {
            using var scope = batch.Open();
            float corner = SkinMath.CornerUnits(frameCorner, area.width, area.height, scale);
            if (pane != null) DrawRounded(area, pane, Color.white, corner, corner);
            Color tint = GUI.color, body = WithAlpha(theme!.Background, Mathf.Max(theme.Opacity, least));
            DrawSlope(frameHighlight, area, frameCorner, tint * Lighter(body, FrameLift), tint * body);
            var sheen = new Rect(area.x - area.width * SheenWidth * 0.3f, area.y - area.height * SheenHeight * 0.55f, area.width * SheenWidth, area.height * SheenHeight);
            DrawMasked(null, sheen, Whole, area, corner, WithAlpha(Color.Lerp(theme.Accent, Color.white, 0.55f), SheenLight * theme.Shine));
            DrawGlossEdge(ring, area, frameCorner, tint);
        }

        private void DrawGlossControl(Rect area, bool isField, float level, Color tint)
        {
            Color body = isField ? theme!.Field : theme!.Button;
            body.a *= theme.Presence;
            if (level > 0) body = Color.Lerp(body, WithAlpha(theme.Bright ? Color.black : Color.white, body.a), level * HoverLight);
            Color top = isField ? body : Lighter(body, ButtonLift);
            DrawSlope(highlight, area, controlCorner, tint * top, tint * (isField ? body : Darker(body, PressedDepth)));
            if (isField) DrawNineSlice(controlRing, area, controlCorner, tint * theme.Edge);
            else DrawGlossEdge(controlRing, area, controlCorner, tint);
        }

        private void DrawGlossPill(Rect area, Color tint)
        {
            tint.a *= theme!.AccentPresence;
            DrawSlope(pill, area, pillCorner, Lighter(tint, PillLift), tint);
        }

        private void DrawGlossEdge(SkinSprite sprite, Rect area, int corner, Color tint)
        {
            Color light = theme!.Bright ? theme.Edge : WithAlpha(Color.white, theme.Edge.a + EdgeLight * theme.Shine);
            DrawSlope(sprite, area, corner, tint * light, tint * WithAlpha(theme.Edge, theme.Edge.a * EdgeShade));
        }

        private Color Lighter(Color color, float amount) => WithAlpha(Color.Lerp(color, Color.white, amount * theme!.Shine), color.a);

        private Color Darker(Color color, float amount) => WithAlpha(Color.Lerp(color, Color.black, amount * theme!.Shine), color.a);

        private void DrawSlope(SkinSprite sprite, Rect area, int cornerPixels, Color top, Color bottom)
        {
            if (area.width <= 0 || area.height <= 0) return;
            SetSlices(area, cornerPixels, sprite.Width);
            for (int row = 0; row < 3; row++)
            {
                float y = sliceY[row], height = sliceY[row + 1] - y;
                if (height <= 0) continue;
                Color from = Color.Lerp(top, bottom, (y - area.y) / area.height), to = Color.Lerp(top, bottom, (y + height - area.y) / area.height);
                for (int column = 0; column < 3; column++)
                {
                    float width = sliceX[column + 1] - sliceX[column];
                    if (width <= 0) continue;
                    var source = new Rect(sliceU[column], sliceV[row + 1], sliceU[column + 1] - sliceU[column], sliceV[row] - sliceV[row + 1]);
                    batch.Add(atlas, sprite, new Rect(sliceX[column], y, width, height), source, from, to, down: true);
                }
            }
        }
    }
}
