// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float ClearWidth = 52;
        private readonly Dictionary<string, (float Value, string Format, string Unit, IFormatProvider Culture, string Text)> numbers = new();

        private string Number(string key, float value, string format, string unit)
        {
            var culture = System.Globalization.CultureInfo.CurrentCulture;
            if (numbers.TryGetValue(key, out var previous) && previous.Value == value &&
                previous.Format == format && previous.Unit == unit && ReferenceEquals(previous.Culture, culture)) return previous.Text;
            string result = value.ToString(format, culture) + unit;
            numbers[key] = (value, format, unit, culture, result);
            return result;
        }

        private string Token()
        {
            int key = sequence++;
            List<string> names = current.Names;
            while (names.Count <= key) names.Add(prefix + "-" + current.Key + names.Count);
            return names[key];
        }

        public void FinishTyping()
        {
            if (host.FieldFocus.Finish(prefix, prefix)) GUIUtility.keyboardControl = 0;
        }

        private string Entry(Rect box, string key, string text, int limit, bool mask)
        {
            var e = Event.current;
            bool edit = Navigation.Take(box, host.Typing, out _, mask ? ControlRole.Other : ControlRole.Text);
            if (startTyping && Navigation.Focused) edit = true;
            if (host.FieldWanted && GUI.enabled)
            {
                host.FieldWanted = false;
                Navigation.Start(Navigation.Cursor - 1, false);
                edit = true;
            }
            bool active = GUI.enabled && GUI.GetNameOfFocusedControl() == key;
            bool tab = host.Keyboard && e.keyCode == KeyCode.Tab && !e.alt && !e.control;
            if (active && e.type == EventType.KeyDown && (tab ||
                e.keyCode is KeyCode.Escape or KeyCode.Return or KeyCode.KeypadEnter))
            {
                if (tab) Navigation.Move(e.shift ? NavigationCommand.Previous : NavigationCommand.Next);
                e.Use();
                host.FieldFocus.Finish(key, key);
                GUIUtility.keyboardControl = 0;
            }
            if (e.type == EventType.Repaint)
            {
                Color outer = Dim();
                skin.DrawControl(box, true, active ? FocusHighlight : 0);
                if (active) skin.DrawFocusRing(box);
                GUI.color = outer;
            }
            Settle();
            GUI.SetNextControlName(key);
            string result = mask ? GUI.PasswordField(box, text, '•', limit, flatField) : GUI.TextField(box, text, limit, flatField);
            if (edit)
            {
                GUI.FocusControl(key);
                host.FieldFocus.Report(key, Over(box), Time.frameCount);
            }
            if (GUI.enabled && (e.type == EventType.Repaint || e.rawType == EventType.MouseDown) &&
                GUI.GetNameOfFocusedControl() == key)
                host.FieldFocus.Report(key, Over(box), Time.frameCount);
            return result;
        }

        public string TextField(string text, int maxLength, Func<string, string>? normalize = null)
        {
            Rect box = row == null ? Narrow(Reserve(Line), FieldRoom) : Reserve(Line);
            string key = Token();
            var result = Entry(box, key, text ?? "", maxLength, false);
            blank = Shell != null && result.Length == 0 && GUI.GetNameOfFocusedControl() != key ? box : null;
            return normalize?.Invoke(result) ?? result;
        }

        internal void Prompt(string text)
        {
            if (blank is not { } field) return;
            blank = null;
            Fitted(new Rect(field.x + ComboInset, field.y, field.width - ComboInset * 2, field.height), Shortened(text, field.width - ComboInset * 2), 0.45f);
        }

        internal string SearchField(string text, int maxLength, string placeholder)
        {
            Rect area = Reserve(Line);
            string key = Token();
            var box = new Rect(area.x, area.y, area.width - ClearWidth - Gap, area.height);
            string result = Entry(box, key, text, maxLength, false);
            if (result.Length == 0 && GUI.GetNameOfFocusedControl() != key) Caption(Style.Gloss ? new Rect(box.x + ComboInset, box.y, box.width - ComboInset, box.height) : box, placeholder, Style.Gloss ? rowLabel! : flat!, 0.5f);
            if (Activate(new Rect(area.xMax - ClearWidth, area.y, ClearWidth, area.height), "Clear", text.Length > 0))
            {
                FinishTyping();
                result = string.Empty;
            }
            last = area;
            return result;
        }

        public string MaskedField(string text, int maxLength, Func<string, string>? normalize = null)
        {
            var result = Entry(row == null ? Narrow(Reserve(Line), FieldRoom) : Reserve(Line), Token(), text ?? "", maxLength, true);
            return normalize?.Invoke(result) ?? result;
        }

        public float Slider(string label, float value, float min, float max, string format = "F2", string unit = "", float step = 0f, bool interactable = true)
        {
            var input = Event.current;
            holdsTrack = false;
            string key = Token();
            string number = Number(key, value, format, unit);
            GUIStyle valueStyle = valueLabel!;
            float measured = TextWidth(number, valueStyle);
            float available = Width - 2;
            float labelWidth = available - PanelMetrics.ValueWidth(available, measured) - 6;
            float height = TextHeight(label, labelWidth, GUI.skin.label);
            bool prior = GUI.enabled;
            GUI.enabled &= interactable && min < max;
            Rect region = rows ? SettingRow(label, SliderRoom, out _) : Labelled(height + Gap + TrackHeight, label);
            try
            {
                bool over = Over(region);
                if (current.Numeric == key)
                {
                    bool cancel = !GUI.enabled || host.CancelTyping || input.type == EventType.KeyDown && input.keyCode == KeyCode.Escape;
                    bool tab = host.Keyboard && input.type == EventType.KeyDown && input.keyCode == KeyCode.Tab;
                    if (tab) Navigation.Move(input.shift ? NavigationCommand.Previous : NavigationCommand.Next);
                    bool submit = input.type == EventType.KeyDown &&
                        (tab || input.keyCode == KeyCode.Return || input.keyCode == KeyCode.KeypadEnter);
                    if (cancel || submit || input.rawType == EventType.MouseDown && !over)
                    {
                        if (GUI.enabled && input.type == EventType.KeyDown) input.Use();
                        current.Numeric = null;
                        host.FieldFocus.Finish(key, key);
                        if (GUI.GetNameOfFocusedControl() == key) GUIUtility.keyboardControl = 0;
                        if (!cancel)
                            value = SliderValue(NumericText.ParseSlider(current.Draft, value, min, max), value, min, max, step);
                    }
                    else
                    {
                        current.Draft = Entry(region, key, current.Draft, 48, false);
                        if (current.FocusEdit && input.type == EventType.Repaint)
                        {
                            GUI.FocusControl(key);
                            host.FieldFocus.Report(key, over, Time.frameCount);
                            current.FocusEdit = false;
                        }
                        return value;
                    }
                }
                bool enter = Navigation.Take(region, host.Typing, out int direction, ControlRole.Other);
                if (enter || GUI.enabled && over && input.type == EventType.MouseDown && input.button == 1)
                {
                    current.Numeric = key;
                    current.Draft = NumericText.Format(value);
                    current.FocusEdit = true;
                    if (!enter) input.Use();
                }
                if (GUI.enabled && over && AdjustWithWheel(input))
                {
                    direction = -Math.Sign(input.delta.y);
                    input.Use();
                }
                if (input.type == EventType.Repaint)
                {
                    if (rows) Text(new Rect(region.xMax - SliderValueRoom, region.y, SliderValueRoom, region.height), number, atRight: true);
                    float width = PanelMetrics.ValueWidth(region.width, measured);
                    var caption = new Rect(region.x, region.y, Mathf.Max(1, region.width - width - 6), height);
                    var amount = new Rect(region.xMax - width, region.y, width, height);
                    if (!rows)
                    {
                        Color previous = Dim(0.8f);
                        Write(caption, label, GUI.skin.label);
                        GUI.color = previous;
                        Caption(amount, number, valueStyle);
                    }
                }
                var track = rows
                    ? new Rect(region.x, region.center.y - TrackHeight / 2, region.width - SliderValueRoom, TrackHeight)
                    : new Rect(region.x, region.yMax - TrackHeight, region.width, TrackHeight);
                float output = Slide(track, value, min, max);
                if (direction != 0) output = value + direction * (step > 0 ? step : (max - min) * PanelNavigation.StepFraction);
                return GUI.enabled ? SliderValue(output, value, min, max, step) : value;
            }
            finally { GUI.enabled = prior; }
        }

        internal void DropHeld()
        {
            current.Held = null;
            GUIUtility.hotControl = 0;
        }

        internal float LateSlider(string label, float value, float min, float max, string format, string unit, float step)
        {
            bool pending = current.Held is { } held && held.Label == label;
            float chosen = Slider(label, pending ? current.Held!.Value.Value : value, min, max, format, unit, step);
            if (holdsTrack)
            {
                current.Held = (label, chosen);
                return value;
            }
            if (pending) current.Held = null;
            return chosen;
        }

        private static float SliderValue(float output, float value, float min, float max, float step)
        {
            if (output == value) return value;
            if (step > 0 && output < max) output = min + step * Mathf.Round((output - min) / step);
            return Mathf.Clamp(output, min, max);
        }
    }
}
