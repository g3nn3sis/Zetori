// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel
    {
        public string TextField(string text, int maxLength, Func<string, string>? normalize = null)
        {
            fieldStyle!.fontSize = ControlFontSize;
            bool focus = focusTarget == FieldName;
            string name = FieldNameAt(fieldIndex++);
            Rect area = NextRect(ButtonHeight);
            DrawFieldBackground(area, name);
            WatchTyping(area, name);
            GUI.SetNextControlName(name);
            string value = GUI.TextField(area, text ?? string.Empty, maxLength, fieldStyle);
            if (focus) TakeFocus(name);
            return normalize != null ? normalize(value) : value;
        }

        public void FinishTyping()
        {
        }

        private void WatchTyping(Rect area, string name)
        {
            Event current = Event.current;
            if (current.type == EventType.Repaint)
            {
                if (GUI.enabled && focusedName == name) host.FieldFocus.Report(name, area.Contains(current.mousePosition), Time.frameCount);
                return;
            }
            if (current.type != EventType.KeyDown || !EndsTyping(current.keyCode) || !host.FieldFocus.Holds(name, Time.frameCount)) return;
            current.Use();
            GUIUtility.keyboardControl = 0;
        }

        private static bool EndsTyping(KeyCode key) => key == KeyCode.Return || key == KeyCode.KeypadEnter || key == KeyCode.Escape;

        private void WatchFieldPress()
        {
            Mouse? mouse = Mouse.current;
            if (mouse != null && PressedThisFrame(mouse)) host.FieldFocus.Press(Time.frameCount);
        }

        private void ApplyFieldRelease()
        {
            if (Event.current.type == EventType.Layout && host.FieldFocus.TakeRelease()) GUIUtility.keyboardControl = 0;
        }

        private static bool PressedThisFrame(Mouse mouse) => mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;

        private string FieldNameAt(int index)
        {
            while (fieldNames.Count <= index) fieldNames.Add($"{FieldName}-{fieldNames.Count}");
            return fieldNames[index];
        }

        private void DrawFieldBackground(Rect area, string name)
        {
            if (Event.current.type != EventType.Repaint) return;
            bool focused = GUI.enabled && focusedName == name;
            DrawControlBackground(area, true, focused ? FocusHighlight : 0f);
            if (!focused) return;
            Color previous = DimWhenDisabled();
            skin.DrawFocusRing(area);
            GUI.color = previous;
        }

        private void TakeFocus(string name)
        {
            GUI.FocusControl(name);
            if (Event.current.type == EventType.Repaint) focusTarget = null;
        }

        public string MaskedField(string text, int maxLength, Func<string, string>? normalize = null)
        {
            fieldStyle!.fontSize = ControlFontSize;
            string name = FieldNameAt(fieldIndex++);
            Rect area = NextRect(ButtonHeight);
            DrawFieldBackground(area, name);
            WatchTyping(area, name);
            GUI.SetNextControlName(name);
            string value = GUI.PasswordField(area, text ?? string.Empty, MaskCharacter, maxLength, fieldStyle);
            return normalize != null ? normalize(value) : value;
        }
    }
}
