// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel
    {
        public void Button(string text, Action? onClick, Action onRightClick, bool interactable = true) => DrawButton(text, onClick, onRightClick, interactable, buttonStyle!);

        private bool DrawButton(string text, Action? onClick, Action? onRightClick, bool interactable, GUIStyle style)
        {
            Rect area = NextRect(ButtonHeight);
            if (Event.current.type == EventType.Repaint) style.fontSize = FittingFontSize(text, area.width - 6f, style);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && interactable;
            Event current = Event.current;
            if (GUI.enabled && onRightClick != null && current.type == EventType.MouseDown && current.button == 1 && area.Contains(current.mousePosition))
            {
                current.Use();
                onRightClick();
            }
            bool pressed = IsPressed(area);
            DrawButtonSurface(pressed ? Shrunk(area) : area, EasedHighlight(area));
            bool clicked = GUI.Button(area, GUIContent.none, GUIStyle.none) | Navigation.Press(area);
            if (Event.current.type == EventType.Repaint) GUI.Label(pressed ? new Rect(area.x, area.y + PressSink, area.width, area.height) : area, text, style);
            if (clicked) onClick?.Invoke();
            GUI.enabled = wasEnabled;
            return clicked;
        }

        private float HighlightOf(Rect area)
        {
            if (!IsHovered(area)) return 0f;
            return IsLeftButtonHeld ? PressedAlpha : HoverAlpha;
        }

        private bool IsHovered(Rect area)
        {
            if (!GUI.enabled || Event.current.type != EventType.Repaint) return false;
            Vector2 mouse = Event.current.mousePosition;
            return area.Contains(mouse) && InViewport(mouse);
        }

        private static bool IsLeftButtonHeld
        {
            get
            {
                Mouse? device = Mouse.current;
                return device != null && device.leftButton.isPressed;
            }
        }

        private bool IsPressed(Rect area) => IsHovered(area) && IsLeftButtonHeld;

        private static Rect Shrunk(Rect area) => Shrunk(area, PressSink);

        private static Rect Shrunk(Rect area, float by) => new Rect(area.x + by, area.y + by, Mathf.Max(1f, area.width - by * 2f), Mathf.Max(1f, area.height - by * 2f));

        private float EasedHighlight(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return 0f;
            int index = easeIndex++;
            while (hoverEase.Count <= index) hoverEase.Add(0f);
            hoverEase[index] = Mathf.MoveTowards(hoverEase[index], HighlightOf(area), Time.unscaledDeltaTime * host.Speed * PressedAlpha / HighlightEaseSeconds);
            return hoverEase[index];
        }

        private void DrawButtonSurface(Rect painted, float eased)
        {
            DrawControlBackground(painted, false, eased);
            if (Event.current.type != EventType.Repaint) return;
            Color previous = DimWhenDisabled();
            skin.DrawControlSheen(painted, Mathf.Lerp(SheenRestAlpha, SheenHoverAlpha, Mathf.Clamp01(eased / HoverAlpha)));
            GUI.color = previous;
        }

        private bool InViewport(Vector2 point) => !inScroll || scrollViewport.Contains(point);

        private void DrawControlBackground(Rect area, bool isField, float highlight)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = DimWhenDisabled();
            skin.DrawControl(area, isField, highlight);
            GUI.color = previous;
        }

        private static Color DimWhenDisabled()
        {
            Color previous = GUI.color;
            if (!GUI.enabled) GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * DisabledAlpha);
            return previous;
        }

        public bool Toggle(string label, bool value, string on = "On", string off = "Off", bool interactable = true)
        {
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && interactable;
            try { return on == "On" && off == "Off" ? DrawSwitch(label, value) : DrawSegments(label, value, on, off); }
            finally { GUI.enabled = wasEnabled; }
        }

        private bool DrawSwitch(string label, bool value)
        {
            int index = toggleIndex++;
            Rect area = NextRect(ButtonHeight);
            DrawButtonSurface(area, EasedHighlight(area));
            bool clicked = GUI.Button(area, GUIContent.none, GUIStyle.none) | Navigation.Press(area);
            if (Event.current.type == EventType.Repaint) PaintSwitch(area, label, SlideToggle(index, value ? 1f : 0f));
            return clicked ? !value : value;
        }

        private void PaintSwitch(Rect area, string label, float slide)
        {
            float width = compact ? CompactSwitchWidth : RegularSwitchWidth;
            float height = compact ? CompactSwitchHeight : RegularSwitchHeight;
            var track = new Rect(area.xMax - SwitchInset - width, area.center.y - height * 0.5f, width, height);
            var labelArea = new Rect(area.x, area.y, track.x - SwitchGap - area.x, area.height);
            rowLabelStyle!.fontSize = FittingFontSize(label, labelArea.width - rowLabelStyle.padding.horizontal, rowLabelStyle);
            float knobSize = height - SwitchKnobInset * 2f;
            float knobX = Mathf.Lerp(track.x + SwitchKnobInset, track.xMax - SwitchKnobInset - knobSize, slide);
            Color previous = DimWhenDisabled();
            GUI.Label(labelArea, label, rowLabelStyle);
            skin.DrawPill(track, Color.Lerp(SwitchOffColor, FillColor(1f), slide));
            skin.DrawDisc(new Rect(knobX, track.center.y - knobSize * 0.5f, knobSize, knobSize), Color.white);
            GUI.color = previous;
        }

        public bool Fold(string title)
        {
            Rect area = NextRect(ButtonHeight);
            DrawButtonSurface(area, EasedHighlight(area));
            if (GUI.Button(area, GUIContent.none, GUIStyle.none) | Navigation.Press(area)) folds.Flip(title);
            unfolding = title;
            if (Event.current.type == EventType.Repaint) PaintFold(area, title);
            return folds.IsShown(title);
        }

        public bool FoldToggle(string label, bool value, out bool open, bool interactable = true)
        {
            int index = toggleIndex++;
            Rect area = NextRect(ButtonHeight);
            var chevronArea = new Rect(area.x, area.y, ChevronAreaWidth, area.height);
            var switchArea = new Rect(chevronArea.xMax, area.y, area.width - ChevronAreaWidth, area.height);
            DrawButtonSurface(area, EasedHighlight(area));
            if (GUI.Button(chevronArea, GUIContent.none, GUIStyle.none) | Navigation.Press(chevronArea)) folds.Flip(label);
            unfolding = label;
            open = folds.IsShown(label);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && interactable;
            try
            {
                bool clicked = GUI.Button(switchArea, GUIContent.none, GUIStyle.none) | Navigation.Press(switchArea);
                if (Event.current.type == EventType.Repaint)
                {
                    PaintChevron(chevronArea, folds.Revealed(label));
                    PaintSwitch(switchArea, label, SlideToggle(index, value ? 1f : 0f));
                }
                return clicked ? !value : value;
            }
            finally { GUI.enabled = wasEnabled; }
        }

        public void Indented(Action draw) => Unfold(draw, true);

        public void Unfold(Action draw) => Unfold(draw, false);

        private void Unfold(Action draw, bool indented)
        {
            if (unfolding is not string title)
            {
                if (indented) DrawIndented(draw);
                else draw();
                return;
            }
            unfolding = null;
            float revealed = folds.Revealed(title);
            bool sliding = revealed < 1f;
            foldHeights.TryGetValue(title, out float fullHeight);
            (Color Color, Rect Viewport) before = sliding ? BeginSlide(revealed, fullHeight) : default;
            try
            {
                GUILayout.BeginVertical();
                try
                {
                    if (indented) DrawIndented(draw);
                    else draw();
                }
                finally { GUILayout.EndVertical(); }
                if (Event.current.type == EventType.Repaint) foldHeights[title] = GUILayoutUtility.GetLastRect().height;
            }
            finally
            {
                if (sliding) EndSlide(before);
            }
        }

        private (Color Color, Rect Viewport) BeginSlide(float revealed, float fullHeight)
        {
            (Color Color, Rect Viewport) before = (GUI.color, scrollViewport);
            Vector2 viewportOnScreen = GUIUtility.GUIToScreenPoint(scrollViewport.position);
            float eased = Easing.SmoothStep(revealed);
            FadeBy(eased);
            GUILayout.BeginScrollView(Vector2.zero, false, false, GUIStyle.none, GUIStyle.none, GUILayout.Height(Mathf.Max(1f, fullHeight * eased)));
            scrollViewport.position = GUIUtility.ScreenToGUIPoint(viewportOnScreen);
            return before;
        }

        private void EndSlide((Color Color, Rect Viewport) before)
        {
            GUILayout.EndScrollView();
            scrollViewport = before.Viewport;
            GUI.color = before.Color;
        }

        private void DrawIndented(Action draw)
        {
            GUILayout.BeginHorizontal(GUILayout.ExpandWidth(true));
            GUILayout.Space(FoldIndent);
            GUILayout.BeginVertical();
            indent += FoldIndent;
            try { draw(); }
            finally
            {
                indent -= FoldIndent;
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }
        }

        private void PaintFold(Rect area, string title)
        {
            var chevronArea = new Rect(area.x, area.y, ChevronAreaWidth, area.height);
            var labelArea = new Rect(chevronArea.xMax, area.y, area.width - ChevronAreaWidth, area.height);
            rowLabelStyle!.fontSize = FittingFontSize(title, labelArea.width - rowLabelStyle.padding.horizontal, rowLabelStyle);
            Color previous = DimWhenDisabled();
            GUI.Label(labelArea, title, rowLabelStyle);
            GUI.color = previous;
            PaintChevron(chevronArea, folds.Revealed(title));
        }

        private void PaintChevron(Rect area, float revealed)
        {
            float turn = Easing.SmoothStep(revealed);
            bool down = turn >= 0.5f;
            float squash = Mathf.Abs(Mathf.Cos(turn * Mathf.PI));
            float width = down ? ArrowWidth : ArrowHeight * squash;
            float height = down ? ArrowHeight * squash : ArrowWidth;
            if (Mathf.Min(width, height) < MinimumArrowHeight) return;
            Color previous = DimWhenDisabled();
            var target = new Rect(area.center.x - width * 0.5f, area.center.y - height * 0.5f, width, height);
            GUI.DrawTextureWithTexCoords(target, down ? arrow : sideArrow, UprightCoordinates);
            GUI.color = previous;
        }

        private bool DrawSegments(string label, bool value, string on, string off)
        {
            int index = toggleIndex++;
            Rect caption = NextRect(Mathf.Max(LabelHeight, WrappedHeight(label, ContentWidth - 2f)));
            Rect segment = NextRect(ButtonHeight);
            lastControl = Rect.MinMaxRect(caption.xMin, caption.yMin, segment.xMax, segment.yMax);
            float half = segment.width * 0.5f;
            var onHalf = new Rect(segment.x, segment.y, half, segment.height);
            var offHalf = new Rect(segment.x + half, segment.y, half, segment.height);
            bool chosenOn = GUI.Button(onHalf, GUIContent.none, GUIStyle.none) | Navigation.Press(onHalf);
            bool chosenOff = GUI.Button(offHalf, GUIContent.none, GUIStyle.none) | Navigation.Press(offHalf);
            if (Event.current.type == EventType.Repaint) PaintSegments(caption, label, onHalf, offHalf, on, off, value, SlideToggle(index, value ? 0f : 1f));
            return chosenOn ? true : chosenOff ? false : value;
        }

        private void PaintSegments(Rect caption, string label, Rect onHalf, Rect offHalf, string on, string off, bool value, float slide)
        {
            Rect segment = Rect.MinMaxRect(onHalf.xMin, onHalf.yMin, offHalf.xMax, offHalf.yMax);
            Color previous = DimWhenDisabled();
            FadeBy(CaptionAlpha);
            GUI.Label(caption, label, labelStyle);
            GUI.color = previous;
            DrawControlBackground(segment, true, 0f);
            DimWhenDisabled();
            Color dimmed = GUI.color;
            var pill = new Rect(onHalf.x + SegmentInset + onHalf.width * slide, segment.y + SegmentInset, onHalf.width - SegmentInset * 2f, segment.height - SegmentInset * 2f);
            skin.DrawPill(pill, FillColor(Mathf.Lerp(0.25f, 0.75f, slide)));
            Rect hovered = value ? offHalf : onHalf;
            float highlight = HighlightOf(hovered);
            if (highlight > 0f) skin.DrawPill(SegmentInnerArea(hovered), PanelSkin.WithAlpha(FillColor(0.5f), highlight));
            float textWidth = onHalf.width - SegmentTextMargin;
            buttonStyle!.fontSize = Mathf.Min(FittingFontSize(on, textWidth, buttonStyle), FittingFontSize(off, textWidth, buttonStyle));
            GUI.color = dimmed;
            FadeBy(Mathf.Lerp(1f, SegmentIdleAlpha, slide));
            GUI.Label(onHalf, on, buttonStyle);
            GUI.color = dimmed;
            FadeBy(Mathf.Lerp(SegmentIdleAlpha, 1f, slide));
            GUI.Label(offHalf, off, buttonStyle);
            GUI.color = previous;
        }

        private static Rect SegmentInnerArea(Rect area) => new Rect(area.x + SegmentInset, area.y + SegmentInset, area.width - SegmentInset * 2f, area.height - SegmentInset * 2f);

        private static void FadeBy(float alpha)
        {
            Color color = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * alpha);
        }

        private float SlideToggle(int index, float target)
        {
            while (toggleSlide.Count <= index) toggleSlide.Add(target);
            toggleSlide[index] = Mathf.MoveTowards(toggleSlide[index], target, Time.unscaledDeltaTime * host.Speed / SwitchSlideSeconds);
            return toggleSlide[index];
        }

        public void Label(string text)
        {
            Rect area = NextRect(Mathf.Max(LabelHeight, WrappedHeight(text, ContentWidth - 2f)));
            Color previous = GUI.color;
            FadeBy(LabelAlpha);
            GUI.Label(area, text, labelStyle);
            GUI.color = previous;
        }

        private float WrappedHeight(string text, float width)
        {
            var key = (text, width);
            if (wrappedHeights.TryGetValue(key, out float height)) return height;
            measured.text = text;
            height = Mathf.Ceil(labelStyle!.CalcHeight(measured, width));
            Remember(wrappedHeights, key, height);
            return height;
        }
    }
}
