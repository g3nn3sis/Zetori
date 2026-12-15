// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using Zetori.UI.Icons;
using Zetori.UI.InGame;
using Zetori.UI.InGame.Visuals;

namespace Zetori.GameCamera.Vr
{
    internal sealed class VrCameraTile
    {
        private const float CapDepth = -0.0145f;
        private const float StripDepth = -0.0004f;
        private const float ContentDepth = -0.0008f;
        private const float ModeIconInset = 0.016f;
        private const float ModeIconRatio = 0.48f;
        private const float ModeLabelInset = 0.030f;
        private const float ModeFontSize = 0.17f;
        private const float ActionIconRise = 0.15f;
        private const float ActionIconRatio = 0.42f;
        private const float ActionLabelDrop = 0.27f;
        private const float ActionLabelRatio = 0.34f;
        private const float ActionLabelMargin = 0.006f;
        private const float ActionFontSize = 0.27f;
        private const float StepFontSize = 0.22f;

        private static readonly Vector2 ModeSize = new Vector2(0.0875f, 0.0429f);
        private static readonly Vector2 ActionSize = new Vector2(0.1004f, 0.080f);
        private static readonly Vector2 StepSize = new Vector2(0.030f, 0.025f);
        private static readonly Vector2 SaveSpotSize = new Vector2(0.080f, 0.025f);
        private static readonly Vector2 MinimumPressHalfSize = new Vector2(0.022f, 0.018f);

        private readonly InGameModel shell;
        private readonly Transform cap;
        private readonly Vector2 center;
        private readonly Material background;
        private Material? icon;
        private Renderer? strip;
        private TextMeshPro label = null!;

        internal VrCameraButton Button { get; }

        private VrCameraTile(InGameModel shell, string name, Vector2 center, Vector2 size)
        {
            this.shell = shell;
            this.center = center;
            cap = new GameObject(name).transform;
            cap.SetParent(shell.Root, false);
            cap.localPosition = new Vector3(center.x, center.y, CapDepth);
            background = shell.CreateMaterial(InGameTheme.IdleColor);
            Renderer face = VrCameraDrawing.Quad(shell, "face", cap, Vector3.zero, size, background);
            Button = new VrCameraButton(cap, face, Vector2.Max(size * 0.5f, MinimumPressHalfSize));
        }

        internal static VrCameraTile Mode(InGameModel shell, IconGlyph glyph, string text, Vector2 center)
        {
            var tile = new VrCameraTile(shell, text, center, ModeSize);
            tile.AddIcon(glyph, new Vector2(ModeIconInset - ModeSize.x * 0.5f, 0f), ModeSize.y * ModeIconRatio);
            var box = new Vector2(ModeSize.x - ModeLabelInset, ModeSize.y);
            tile.AddLabel(text, new Vector2(ModeLabelInset * 0.5f, 0f), box, ModeFontSize, TextAlignmentOptions.Left);
            return tile;
        }

        internal static VrCameraTile Action(InGameModel shell, IconGlyph glyph, string text, Vector2 center)
        {
            var tile = new VrCameraTile(shell, text, center, ActionSize);
            tile.AddIcon(glyph, new Vector2(0f, ActionSize.y * ActionIconRise), ActionSize.y * ActionIconRatio);
            var box = new Vector2(ActionSize.x - ActionLabelMargin, ActionSize.y * ActionLabelRatio);
            tile.AddLabel(text, new Vector2(0f, -ActionSize.y * ActionLabelDrop), box, ActionFontSize, TextAlignmentOptions.Center);
            tile.AddStrip(ActionSize);
            return tile;
        }

        internal static VrCameraTile SaveSpot(InGameModel shell, Vector2 center)
        {
            const string label = "SAVE SPOT";
            var tile = new VrCameraTile(shell, label, center, SaveSpotSize);
            tile.AddLabel(label, Vector2.zero, SaveSpotSize, ModeFontSize, TextAlignmentOptions.Center);
            return tile;
        }

        internal static VrCameraTile Step(InGameModel shell, string text, Vector2 center)
        {
            var tile = new VrCameraTile(shell, text, center, StepSize);
            tile.AddLabel(text, Vector2.zero, StepSize, StepFontSize, TextAlignmentOptions.Center);
            return tile;
        }

        internal void Paint(bool lit, bool available, Color accent)
        {
            Color tint = InGameTheme.AccentAt(center, accent, Zetori.UI.Gradients.PanelGradient.Ramp);
            VrCameraDrawing.Paint(background, Background(lit, available, tint));
            label.color = !available ? InGameTheme.DisabledTextColor : lit ? InGameTheme.TextOn(tint) : InGameTheme.TextColor;
            if (icon != null)
                VrCameraDrawing.Paint(icon, !available ? InGameTheme.DisabledTextColor : lit ? InGameTheme.TextOn(tint) : InGameTheme.LiftedIcon(tint));
            PaintStrip(available && !lit, tint);
        }

        private static Color Background(bool lit, bool available, Color tint)
        {
            if (available) return lit ? tint : InGameTheme.IdleColor;
            return lit ? Color.Lerp(InGameTheme.DisabledColor, tint, InGameTheme.DisabledActiveTint) : InGameTheme.DisabledColor;
        }

        private void PaintStrip(bool shown, Color tint)
        {
            if (strip == null) return;
            if (strip.gameObject.activeSelf != shown) strip.gameObject.SetActive(shown);
            if (shown) VrCameraDrawing.Paint(strip.sharedMaterial, Color.Lerp(InGameTheme.IdleColor, tint, InGameTheme.TileStripTint));
        }

        private void AddIcon(IconGlyph glyph, Vector2 offset, float size)
        {
            icon = shell.CreateMaterial(InGameTheme.TextColor);
            VrCameraDrawing.Icon(shell, glyph, cap, new Vector3(offset.x, offset.y, ContentDepth), size, icon);
        }

        private void AddLabel(string text, Vector2 offset, Vector2 box, float fontSize, TextAlignmentOptions alignment)
        {
            label = VrCameraDrawing.Text(shell, "label", cap, new Vector3(offset.x, offset.y, ContentDepth), box, fontSize, alignment);
            label.text = text;
        }

        private void AddStrip(Vector2 size)
        {
            var position = new Vector3(0f, (InGameTheme.TileStripHeight - size.y) * 0.5f, StripDepth);
            var area = new Vector2(size.x, InGameTheme.TileStripHeight);
            strip = VrCameraDrawing.Quad(shell, "strip", cap, position, area, shell.CreateMaterial(InGameTheme.IdleColor));
        }
    }
}
