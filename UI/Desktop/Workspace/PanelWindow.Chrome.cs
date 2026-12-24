// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float HoverAlpha = 0.16f;
        private const float PressedAlpha = 0.32f;
        private const float HighlightEaseSeconds = 0.1f;
        private const float SheenRestAlpha = 0.05f;
        private const float SheenHoverAlpha = 0.09f;
        private const float PressSink = 1;
        private const float DisabledAlpha = 0.5f;
        private const float FocusHighlight = 0.22f;
        private const float FoldInset = 7;
        private const float FoldAreaWidth = FoldInset + ArrowWidth + 4;
        private const float SwitchInset = 6;
        private const float SwitchGap = 6;
        private const float SwitchKnobInset = 1;
        private const float SwitchSlideSeconds = 0.12f;
        private const float TrackThickness = 8;
        private const float KnobHoverGrowth = 0.5f;
        private const float KnobDragGrowth = 1;
        private const float KnobGrowthSpeed = 6;
        private const float ShimmerSeconds = 1.4f;
        private static readonly Color SwitchOff = new(0.32f, 0.33f, 0.38f, 0.6f);

        private Texture2D? sideArrow;
        private int switchNumber;
        private const float RippleSeconds = 0.6f;

        private void BuildChrome()
        {
            var none = new RectOffset(0, 0, 0, 0);
            appearance.Sizes.Clear();
            appearance.Heights.Clear();
            appearance.Widths.Clear();
            appearance.Flat = new GUIStyle(Style.Skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(3, 3, 1, 1),
                margin = none
            };
            appearance.Row = new GUIStyle(Style.Skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(5, 2, 0, 0),
                margin = none
            };
            appearance.Value = new GUIStyle(Style.Skin.label)
            {
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                clipping = TextClipping.Clip,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(2, 2, 0, 0),
                margin = none
            };
            appearance.Entry = new GUIStyle(Style.Skin.textField)
            {
                clipping = TextClipping.Clip,
                padding = new RectOffset(4, 4, 1, 1),
                margin = none,
                alignment = TextAnchor.MiddleCenter
            };
            Clear(flat!);
            flatField!.fixedHeight = 0;
            Clear(flatField);
            sideArrow ??= Textures.CreateRightTriangle(ArrowTextureHeight, ArrowTextureWidth);
        }

        private static void Clear(GUIStyle style)
        {
            style.normal.background = style.hover.background = style.active.background = style.focused.background = null;
            style.onNormal.background = style.onHover.background = style.onActive.background = style.onFocused.background = null;
        }

        private Color Dim(float opacity = 1)
        {
            Color previous = GUI.color;
            if (!GUI.enabled) GUI.color *= new Color(1, 1, 1, DisabledAlpha);
            GUI.color *= new Color(1, 1, 1, opacity);
            return previous;
        }

        private int Fit(string caption, float width, GUIStyle style)
        {
            var key = (caption, width, style);
            if (appearance.Sizes.TryGet(key, out int known)) return known;
            int size = PanelMetrics.Font(Style.FontSize, Style.Compact);
            int previous = style.fontSize;
            measure.text = caption;
            try
            {
                for (; size > 8; size--)
                {
                    style.fontSize = size;
                    if (style.CalcSize(measure).x <= width) break;
                }
            }
            finally { style.fontSize = previous; }
            appearance.Sizes.Add(key, size);
            return size;
        }

        private void Caption(Rect area, string text, GUIStyle style, float opacity = 1, int? size = null, Color? ink = null)
        {
            if (Event.current.type != EventType.Repaint || area.width <= 0) return;
            int points = style.fontSize;
            Color before = style.normal.textColor;
            Color previous = Dim(opacity);
            try
            {
                if (ink is { } color) style.normal.textColor = style.hover.textColor = color;
                style.fontSize = size ?? Fit(text, area.width, style);
                GUI.Label(area, text, style);
            }
            finally
            {
                if (ink.HasValue) style.normal.textColor = style.hover.textColor = before;
                style.fontSize = points;
                GUI.color = previous;
            }
        }

        private static Rect Shrunk(Rect area, float by) =>
            new(area.x + by, area.y + by, Mathf.Max(1, area.width - by * 2), Mathf.Max(1, area.height - by * 2));

        internal void DrawTileFrame(Rect area, bool selected) =>
            skin.DrawControl(area, false, selected ? PressedAlpha : GUI.enabled && Over(area) ? HoverAlpha : 0);

        internal void DrawGrip(Rect area)
        {
            float strength = GUI.enabled && Over(area) ? 1 : 0.6f;
            Color accent = PanelSkin.WithAlpha(Accent(0.5f), strength);
            float thickness = Mathf.Min(3, Mathf.Min(area.width, area.height));
            float w = area.width > area.height ? area.width * 0.6f : thickness;
            float h = area.width > area.height ? thickness : area.height * 0.6f;
            skin.DrawPill(new Rect(area.center.x - w / 2, area.center.y - h / 2, w, h), accent);
        }

        private float Highlight(Rect area)
        {
            var e = Event.current;
            if (e.type != EventType.Repaint) return 0;
            int index = buttonNumber++;
            while (current.Highlights.Count <= index) current.Highlights.Add(0);
            bool hovered = GUI.enabled && Over(area);
            bool pressed = hovered && Pointer.Held;
            float target = hovered ? pressed ? PressedAlpha : HoverAlpha : 0;
            return current.Highlights[index] = Approach(current.Highlights[index], target, HighlightEaseSeconds, PressedAlpha);
        }

        private bool Surface(Rect area, bool field = false, bool sink = false)
        {
            if (Event.current.type != EventType.Repaint) return false;
            float level = Highlight(area);
            bool over = GUI.enabled && Over(area);
            bool pressed = over && Pointer.Held;
            Rect painted = pressed && sink ? Shrunk(area, PressSink) : area;
            Color previous = Dim();
            try
            {
                skin.DrawControlGlow(painted, level / HoverAlpha);
                skin.DrawControl(painted, field, level);
                if (!field) skin.DrawControlSheen(painted, Mathf.Lerp(SheenRestAlpha, SheenHoverAlpha, level / HoverAlpha));
                PaintRipple(painted, over);
            }
            finally { GUI.color = previous; }
            return pressed && sink;
        }

        private void PaintRipple(Rect area, bool over)
        {
            if (Style.Ripple <= 0 || ReduceMotion) return;
            int control = buttonNumber - 1;
            if (over && Pointer.LeftPressed)
            {
                current.RippleControl = control;
                current.RippleOrigin = Event.current.mousePosition - area.position;
                current.RippleAge = 0;
            }
            if (current.RippleControl != control) return;
            current.RippleAge += ControlDelta / RippleSeconds;
            if (current.RippleAge >= 1) current.RippleControl = -1;
            else skin.DrawRipple(area, current.RippleOrigin, current.RippleAge);
        }

        private void PaintArrow(Vector2 center, float amount, bool sideways)
        {
            if (Event.current.type != EventType.Repaint) return;
            float turn = Mathf.Cos(Easing.SmoothStep(amount) * Mathf.PI);
            bool right = sideways && turn > 0;
            float size = ArrowHeight * Mathf.Abs(turn);
            if (size < MinimumArrowHeight) return;
            float width = right ? size : ArrowWidth;
            float height = right ? ArrowWidth : size;
            var area = new Rect(center.x - width / 2, center.y - height / 2, width, height);
            Color previous = Dim();
            GUI.color *= Style.Text;
            GUI.DrawTextureWithTexCoords(area, right ? sideArrow : arrow, sideways || turn > 0 ? Upright : Flipped);
            GUI.color = previous;
        }

        private float ControlDelta => Time.unscaledDeltaTime * Style.AnimationSpeed;

        private float Approach(float current, float target, float seconds, float distance) =>
            ReduceMotion ? target : Mathf.MoveTowards(current, target, ControlDelta * distance / seconds);

        private float Ease(float target, float seconds)
        {
            if (Event.current.type != EventType.Repaint) return target;
            int index = switchNumber++;
            while (current.Slides.Count <= index) current.Slides.Add(target);
            return current.Slides[index] = Approach(current.Slides[index], target, seconds, 1);
        }

        private void PaintSwitch(Rect area, string label, bool value)
        {
            float slide = Ease(value ? 1 : 0, SwitchSlideSeconds);
            if (Event.current.type != EventType.Repaint) return;
            float width = Style.Compact ? 20 : 24, height = Style.Compact ? 10 : 12;
            var track = new Rect(area.xMax - SwitchInset - width, area.center.y - height * 0.5f, width, height);
            float knob = height - SwitchKnobInset * 2;
            float x = Mathf.Lerp(track.x + SwitchKnobInset, track.xMax - SwitchKnobInset - knob, slide);
            Caption(new Rect(area.x, area.y, track.x - SwitchGap - area.x, area.height), label, rowLabel!);
            Color previous = Dim();
            Color on = Accent(1);
            skin.DrawControlGlow(Shrunk(track, 1), slide * 0.8f, on);
            skin.DrawPill(track, Color.Lerp(SwitchOff, on, slide));
            skin.DrawDisc(new Rect(x, track.center.y - knob * 0.5f, knob, knob),
                PanelSkin.NeedsDarkInk(Color.white, on) ? Color.Lerp(Color.white, PanelSkin.DarkInk, slide) : Color.white);
            GUI.color = previous;
        }

        private void PaintFold(Rect area, string title)
        {
            if (Event.current.type != EventType.Repaint) return;
            float x = area.x + FoldAreaWidth / 2;
            PaintArrow(new Vector2(x, area.center.y), current.Folds.Revealed(title), true);
        }

        private void PaintScrollFades(Rect view, float offset, float extent)
        {
            if (Event.current.type != EventType.Repaint) return;
            float length = Mathf.Min(PanelSkin.FadeLength, view.height * 0.5f);
            Color color = Style.PanelColor;
            if (offset > 0.5f) skin.DrawFade(new Rect(view.x, view.y, view.width, length), true, color);
            if (offset < extent - view.height - 0.5f) skin.DrawFade(new Rect(view.x, view.yMax - length, view.width, length), false, color);
        }
    }
}
