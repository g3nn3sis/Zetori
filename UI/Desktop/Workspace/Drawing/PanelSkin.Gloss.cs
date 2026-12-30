// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal sealed partial class PanelSkin
    {
        private const float FrameLift = 0.075f, CardLift = 0.05f, ButtonLift = 0.2f, PillLift = 0.3f;
        private const float EdgeLight = 0.24f, EdgeShade = 0.55f;
        private const float HoverLight = 0.3f, PressedDepth = 0.1f;
        private const float SheenLight = 0.13f, SheenWidth = 0.95f, SheenHeight = 0.9f;
        private const float RailShade = 0.22f, BrightRailShade = 0.05f;
        private const float BeadRadius = 2.5f;
        private const float CardAlpha = 0.86f, CardShadow = 0.55f;

        private SkinSprite bead = null!;
        private int beadCorner;

        private void AddBead()
        {
            beadCorner = SkinMath.Px(BeadRadius, scale);
            bead = Rounded(beadCorner * 2 + 2, Color.white, Color.white, 0, beadCorner);
        }

        internal void DrawCard(Rect area, float lift)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            Color outer = Tint(new Color(1, 1, 1, CardShadow));
            DrawShadow(area, 1);
            GUI.color = outer;
            var key = new StampKey(StampShape.Card, area.size, outer, lift);
            if (Stamped(key, area.position)) return;
            Color card = WithAlpha(theme!.Card, theme.Glass ? CardAlpha : 1);
            DrawSlope(frameHighlight, area, frameCorner, outer * Lighter(card, CardLift * (1 + lift)), outer * card);
            DrawGlossEdge(ring, area, frameCorner, outer);
            Keep(key);
        }

        internal void DrawRail(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var scope = batch.Open();
            float shade = theme!.Bright ? BrightRailShade : RailShade;
            DrawNineSlice(frameHighlight, area, frameCorner, GUI.color * new Color(0, 0, 0, shade));
            DrawNineSlice(ring, area, frameCorner, GUI.color * WithAlpha(theme.Edge, theme.Edge.a * EdgeShade));
        }

        internal void DrawChosen(Rect area, float amount)
        {
            if (Event.current.type != EventType.Repaint || amount <= 0) return;
            using var scope = batch.Open();
            Color tint = GUI.color * new Color(1, 1, 1, amount);
            DrawControlGlow(area, amount, theme!.Accent);
            DrawSlope(highlight, area, controlCorner, tint * Lighter(theme.Accent, PillLift), tint * theme.Accent);
            DrawSlope(controlRing, area, controlCorner, tint * new Color(1, 1, 1, EdgeLight + theme.Shine * EdgeLight), tint * new Color(1, 1, 1, 0));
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
            Color trough = theme!.Bright ? new Color(0, 0, 0, RailShade) : WithAlpha(theme.Field, 1);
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

        private void DrawGlossFrame(Rect area, Texture? pane)
        {
            using var scope = batch.Open();
            float corner = SkinMath.CornerUnits(frameCorner, area.width, area.height, scale);
            if (pane != null) DrawRounded(area, pane, Color.white, corner, corner);
            Color tint = GUI.color, body = WithAlpha(theme!.Background, theme.Opacity);
            DrawSlope(frameHighlight, area, frameCorner, tint * Lighter(body, FrameLift), tint * body);
            var sheen = new Rect(area.x - area.width * SheenWidth * 0.3f, area.y - area.height * SheenHeight * 0.55f, area.width * SheenWidth, area.height * SheenHeight);
            DrawMasked(null, sheen, Whole, area, corner, WithAlpha(Color.Lerp(theme.Accent, Color.white, 0.55f), SheenLight * theme.Shine));
            DrawGlossEdge(ring, area, frameCorner, tint);
        }

        private void DrawGlossControl(Rect area, bool isField, float level, Color tint)
        {
            Color body = isField ? theme!.Field : theme!.Button;
            if (level > 0) body = Color.Lerp(body, theme.Bright ? Color.black : Color.white, level * HoverLight);
            Color top = isField ? body : Lighter(body, ButtonLift);
            DrawSlope(highlight, area, controlCorner, tint * top, tint * (isField ? body : Darker(body, PressedDepth)));
            if (isField) DrawNineSlice(controlRing, area, controlCorner, tint * theme.Edge);
            else DrawGlossEdge(controlRing, area, controlCorner, tint);
        }

        private void DrawGlossPill(Rect area, Color tint) => DrawSlope(pill, area, pillCorner, Lighter(tint, PillLift), tint);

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
