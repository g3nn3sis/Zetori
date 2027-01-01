// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop
{
    internal interface IControlSurface
    {
        ControlRow Row();

        void Indented(Action draw);

        Vector2 ScrollArea(Vector2 scroll, float maximumHeight, int buttonRows, Action draw);

        bool Fold(string title);

        bool FoldToggle(string label, bool value, out bool open, bool interactable = true);

        void Label(string text);

        void Button(string text, Action? onClick, bool interactable = true);

        void Button(string text, Action? onClick, Action onRightClick, bool interactable = true);

        bool Toggle(string label, bool value, string on = "On", string off = "Off", bool interactable = true);

        int Choice(string label, int selected, IReadOnlyList<string> options, bool interactable = true);

        void ProgressBar(float fraction);

        float Slider(string label, float value, float min, float max, string format = "F2", string unit = "", float step = 0f, bool interactable = true);

        string TextField(string text, int maxLength, Func<string, string>? normalize = null);

        string MaskedField(string text, int maxLength, Func<string, string>? normalize = null);

        void FinishTyping();

        Color ColorPicker(Color color);

        void ColorSwatch(Color color);

        void Hint(string text);

        void Confirm(Confirmation confirmation);
    }
}
