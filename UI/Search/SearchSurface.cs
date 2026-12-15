// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Search
{
    internal sealed class SearchSurface<T> : IPanelSurface
    {
        private const string ValueSeparator = ": ";
        private const string ColorPickerLabel = "Color Wheel";

        private readonly List<SearchEntry<T>> entries;
        private readonly HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private T panel = default!;
        private string title = string.Empty;
        private SearchEntry<T>? last;
        private string currentFold = string.Empty;
        private string lastHeader = string.Empty;

        internal SearchSurface(List<SearchEntry<T>> entries) => this.entries = entries;

        internal void Begin(T id, string panelTitle)
        {
            panel = id;
            title = panelTitle;
            seen.Clear();
            last = null;
            currentFold = string.Empty;
            lastHeader = string.Empty;
        }

        public void Label(string text) => last = null;

        public void Button(string text, Action? onClick, bool interactable = true) => Record(text);

        public void Button(string text, Action? onClick, Action onRightClick, bool interactable = true) => Record(text);

        public bool Toggle(string label, bool value, string on = "On", string off = "Off", bool interactable = true)
        {
            Record(label);
            return value;
        }

        public bool Fold(string title)
        {
            Record(title, title);
            lastHeader = title;
            return true;
        }

        public bool FoldToggle(string label, bool value, out bool open, bool interactable = true)
        {
            Record(label, label);
            lastHeader = label;
            open = true;
            return value;
        }

        public void Indented(Action draw)
        {
            currentFold = lastHeader;
            try { draw(); }
            finally { currentFold = string.Empty; }
        }

        public int Choice(string label, int selected, IReadOnlyList<string> options, bool interactable = true)
        {
            Record(label);
            return selected;
        }

        public float Slider(string label, float value, float min, float max, string format = "F2", string unit = "", float step = 0f, bool interactable = true)
        {
            Record(label);
            return value;
        }

        public void ProgressBar(float fraction) => last = null;

        public string TextField(string text, int maxLength, Func<string, string>? normalize = null)
        {
            last = null;
            return text;
        }

        public string MaskedField(string text, int maxLength, Func<string, string>? normalize = null)
        {
            last = null;
            return text;
        }

        public void FinishTyping()
        {
        }

        public void ColorSwatch(Color color) => last = null;

        public Color ColorPicker(Color color)
        {
            Record(ColorPickerLabel);
            return color;
        }

        public PanelRow Row() => default;

        public Vector2 ScrollArea(Vector2 scroll, float maximumHeight, int buttonRows, Action draw)
        {
            draw();
            return scroll;
        }

        public void Hint(string text)
        {
            if (last != null && last.Help.Length == 0) last.Help = text;
        }

        private void Record(string text) => Record(text, currentFold);

        private void Record(string text, string fold)
        {
            int separator = text.IndexOf(ValueSeparator, StringComparison.Ordinal);
            string label = (separator > 0 ? text.Substring(0, separator) : text).Trim();
            if (label.Length < 2 || !seen.Add(label))
            {
                last = null;
                return;
            }
            last = new SearchEntry<T>(panel, title, label, string.Empty, fold, false);
            entries.Add(last);
        }
    }
}
