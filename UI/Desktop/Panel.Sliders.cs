// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel
    {
        public float Slider(string label, float value, float min, float max, string format = "F2", string unit = "", float step = 0f, bool interactable = true)
        {
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && interactable;
            try { return DrawSlider(label, value, min, max, format, unit, step); }
            finally { GUI.enabled = wasEnabled; }
        }

        private float DrawSlider(string label, float value, float min, float max, string format, string unit, float step)
        {
            string valueText = $"{value.ToString(format)}{unit}";
            float valueWidth = ValueWidth(valueText);
            float labelWidth = Mathf.Max(ContentWidth * MinimumLabelShare, ContentWidth - 2f - valueWidth - ValueGap);
            int index = sliderIndex++;
            if (editingSlider == index && (!GUI.enabled || Time.frameCount > sliderEditFrame + 1)) StopEditingSlider();
            bool editing = editingSlider == index;
            Rect top = NextRect(Mathf.Max(LabelHeight, WrappedHeight(label, labelWidth)));
            if (!editing) DrawSliderHeader(top, label, valueText, labelWidth, valueWidth);
            Rect track = NextRect(SliderHeight);
            Rect whole = Rect.MinMaxRect(top.xMin, top.yMin, track.xMax, track.yMax);
            lastControl = whole;
            if (editing) return EditValue(whole, value, min, max);
            value = SliderInput(index, whole, value, min, max, step);
            int direction = Navigation.Step(whole);
            if (direction != 0) value = Mathf.Clamp(value + direction * (step > 0f ? step : (max - min) / 100f), min, max);
            return SlideTrack(track, value, min, max, index, null, TrackThickness);
        }

        private void DrawSliderHeader(Rect top, string label, string valueText, float labelWidth, float valueWidth)
        {
            Color previous = GUI.color;
            FadeBy(SliderLabelAlpha);
            GUI.Label(new Rect(top.x, top.y, labelWidth, top.height), label, labelStyle);
            GUI.color = previous;
            GUI.Label(new Rect(top.xMax - valueWidth, top.y, valueWidth, top.height), valueText, valueStyle);
        }

        private float ValueWidth(string text)
        {
            var key = (text, 0f);
            if (valueWidths.TryGetValue(key, out float width)) return width;
            measured.text = text;
            width = Mathf.Ceil(valueStyle!.CalcSize(measured).x);
            Remember(valueWidths, key, width);
            return width;
        }

        private float SlideTrack(Rect track, float value, float min, float max, int index, Color? ramp, float thickness)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive, track);
            var bar = new Rect(track.x + KnobWidth * 0.5f, track.center.y - thickness * 0.5f, Mathf.Max(1f, track.width - KnobWidth), thickness);
            Event current = Event.current;
            switch (current.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (!GUI.enabled || current.button != 0 || !track.Contains(current.mousePosition) || !InViewport(current.mousePosition)) break;
                    GUIUtility.hotControl = id;
                    value = ValueAt(bar, current.mousePosition.x, min, max);
                    GUI.changed = true;
                    current.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != id) break;
                    value = ValueAt(bar, current.mousePosition.x, min, max);
                    GUI.changed = true;
                    current.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != id) break;
                    GUIUtility.hotControl = 0;
                    current.Use();
                    break;
                case EventType.Repaint:
                    PaintTrack(track, bar, Mathf.InverseLerp(min, max, value), index, GUIUtility.hotControl == id, ramp);
                    break;
            }
            return value;
        }

        private static float ValueAt(Rect bar, float x, float min, float max) => Mathf.Lerp(min, max, Mathf.InverseLerp(bar.xMin, bar.xMax, x));

        private void PaintTrack(Rect track, Rect bar, float fraction, int index, bool dragging, Color? ramp)
        {
            Vector2 mouse = Event.current.mousePosition;
            bool hovering = GUI.enabled && track.Contains(mouse) && InViewport(mouse);
            float growth = GrowKnob(index, dragging ? KnobDragGrowth : hovering ? KnobHoverGrowth : 0f);
            Color previous = DimWhenDisabled();
            var groove = new Rect(track.x, bar.y, track.width, bar.height);
            float knobX = bar.x + bar.width * fraction;
            skin.DrawControl(groove, false, hovering || dragging ? HoverAlpha : 0f);
            var inside = new Rect(groove.x + TrackInset, groove.y + TrackInset, groove.width - TrackInset * 2f, groove.height - TrackInset * 2f);
            if (ramp is Color full) PaintRamp(inside, full);
            else if (knobX > inside.x) skin.DrawSolid(new Rect(inside.x, inside.y, Mathf.Min(knobX, inside.xMax) - inside.x, inside.height), FillColor(fraction));
            var knob = new Rect(knobX - KnobWidth * 0.5f, track.y + KnobInset, KnobWidth, track.height - KnobInset * 2f);
            skin.DrawControl(knob, false, Mathf.Lerp(KnobRestHighlight, PressedAlpha + KnobRestHighlight, growth), groove);
            GUI.color = previous;
        }

        private void PaintRamp(Rect inside, Color full)
        {
            Color previous = PanelSkin.Tint(Color.black);
            GUI.DrawTexture(inside, Texture2D.whiteTexture);
            GUI.color = previous * full;
            GUI.DrawTexture(inside, host.Wheel.Ramp);
            GUI.color = previous;
        }

        private Color FillColor(float fraction) => host.Gradient.Active ? host.Gradient.Sample(fraction) : (Color)accent;

        private float GrowKnob(int index, float target)
        {
            while (knobGrowth.Count <= index) knobGrowth.Add(0f);
            knobGrowth[index] = Mathf.MoveTowards(knobGrowth[index], target, Time.unscaledDeltaTime * host.Speed * KnobGrowthSpeed);
            return knobGrowth[index];
        }

        private static Rect Centered(Vector2 center, float size) => new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);

        private float SliderInput(int index, Rect area, float value, float min, float max, float step = 0f)
        {
            Event current = Event.current;
            Vector2 mouse = current.mousePosition;
            if (!GUI.enabled || !area.Contains(mouse) || !InViewport(mouse)) return value;
            if (current.type == EventType.ScrollWheel && current.delta.y != 0f)
            {
                current.Use();
                return Mathf.Clamp(value - Mathf.Sign(current.delta.y) * Mathf.Max(step, (max - min) * WheelStep), min, max);
            }
            if (current.type != EventType.MouseDown) return value;
            if (current.button == 1)
            {
                current.Use();
                BeginEditing(index, value);
            }
            else if (current.button == 0 && current.clickCount == 2) resetSlider = true;
            return value;
        }

        private void BeginEditing(int index, float value)
        {
            editingSlider = index;
            sliderText = value.ToString("0.###", CultureInfo.InvariantCulture);
            commitSlider = false;
            focusTarget = SliderFieldName;
            sliderEditFrame = Time.frameCount;
        }

        private float EditValue(Rect area, float value, float min, float max)
        {
            Event current = Event.current;
            sliderEditFrame = Time.frameCount;
            if (current.type == EventType.Repaint) host.FieldFocus.Report(SliderFieldName, area.Contains(current.mousePosition), Time.frameCount);
            bool enter = current.type == EventType.KeyDown && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter);
            if (enter || commitSlider || (current.type == EventType.MouseDown && !area.Contains(current.mousePosition)))
            {
                if (enter) current.Use();
                return CommitValue(value, min, max);
            }
            if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
            {
                current.Use();
                StopEditingSlider();
                return value;
            }
            fieldStyle!.fontSize = ControlFontSize;
            DrawFieldBackground(area, SliderFieldName);
            GUI.SetNextControlName(SliderFieldName);
            sliderText = GUI.TextField(area, sliderText, ValueLength, fieldStyle);
            if (focusTarget == SliderFieldName) TakeFocus(SliderFieldName);
            return value;
        }

        private float CommitValue(float value, float min, float max)
        {
            StopEditingSlider();
            string text = sliderText.Trim();
            bool parsed = float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float typed)
                || float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out typed);
            return parsed ? Mathf.Clamp(typed, min, max) : value;
        }

        private void StopEditingSlider()
        {
            editingSlider = NotEditing;
            commitSlider = false;
            if (focusTarget == SliderFieldName) focusTarget = null;
        }

        private void WatchSliderEdit()
        {
            if (editingSlider == NotEditing) return;
            if (!Expanded)
            {
                StopEditingSlider();
                return;
            }
            if (ClickedOutside()) commitSlider = true;
        }

        private bool ClickedOutside()
        {
            Mouse? mouse = Mouse.current;
            if (mouse == null || !PressedThisFrame(mouse)) return false;
            return !rect.Contains(PointerOf(mouse));
        }

        public void ProgressBar(float fraction)
        {
            Rect area = NextRect(SliderHeight);
            float filled = Mathf.Clamp01(fraction);
            var groove = new Rect(area.x, area.center.y - TrackThickness * 0.5f, area.width, TrackThickness);
            skin.DrawControl(groove, false, 0f);
            var inside = new Rect(groove.x + TrackInset, groove.y + TrackInset, (groove.width - TrackInset * 2f) * filled, groove.height - TrackInset * 2f);
            if (filled <= 0f) return;
            skin.DrawSolid(inside, FillColor(filled));
            if (filled < 1f) skin.DrawShimmer(inside, Time.unscaledTime % ShimmerSeconds / ShimmerSeconds);
        }
    }
}
