// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;

namespace Zetori.UI
{
    internal interface IPanelSurface
    {
        void Label(string text);

        void Button(string text, Action? onClick, bool interactable = true);

        void Button(string text, Action? onClick, Action onRightClick, bool interactable = true);

        bool Toggle(string label, bool value, string on = "On", string off = "Off", bool interactable = true);

        bool Fold(string title);

        bool FoldToggle(string label, bool value, out bool open, bool interactable = true);

        void Indented(Action draw);

        int Choice(string label, int selected, IReadOnlyList<string> options, bool interactable = true);

        float Slider(string label, float value, float min, float max, string format = "F2", string unit = "", float step = 0f, bool interactable = true);

        void ProgressBar(float fraction);

        string TextField(string text, int maxLength, Func<string, string>? normalize = null);

        string MaskedField(string text, int maxLength, Func<string, string>? normalize = null);

        void FinishTyping();

        void ColorSwatch(Color color);

        Color ColorPicker(Color color);

        void HorizontalArea(Action draw);

        Vector2 ScrollArea(Vector2 scroll, float maximumHeight, int buttonRows, Action draw);

        void Hint(string text);

        void Hint(ConfigEntryBase entry);
    }
}
