// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Search
{
    internal sealed class SearchSurface<T> : IControlSurface
    {
        private readonly Stack<string> trail = new();
        private readonly List<SearchEntry<T>> index;
        private readonly HashSet<string> labels = new(StringComparer.OrdinalIgnoreCase);
        private readonly T key;
        private readonly string caption;
        private string section = "";
        private SearchEntry<T>? recent;

        internal SearchSurface(List<SearchEntry<T>> entries, T id = default!, string title = "")
        {
            index = entries;
            key = id;
            caption = title;
        }

        private void Clear() => recent = null;

        private void Capture(string label, bool group = false)
        {
            if (group) section = label;
            int split = label.IndexOf(": ", StringComparison.Ordinal);
            var name = (split < 1 ? label : label.Substring(0, split)).Trim();
            var parents = trail.Reverse().Where(s => s.Length != 0);
            string[] path = (group ? parents.Append(label) : parents).ToArray();
            Clear();
            if (name.Length == 0 || !labels.Add(string.Join("\0", path) + "\0" + name)) return;
            recent = new(key, caption, name, path);
            index.Add(recent);
        }

        public void Label(string text) => Clear();

        public void Button(string text, Action? onClick, bool interactable = true) => Capture(text);

        public void Button(string text, Action? onClick, Action onRightClick, bool interactable = true) => Capture(text);

        public bool Toggle(string label, bool value, string on = "On", string off = "Off", bool interactable = true) { Capture(label); return value; }

        public bool Fold(string title) { Capture(title, true); return true; }

        public bool FoldToggle(string label, bool value, out bool open, bool interactable = true) { open = true; Capture(label, true); return value; }

        public void Indented(Action draw)
        {
            trail.Push(section);
            try { draw(); }
            finally { trail.Pop(); }
        }

        public int Choice(string label, int selected, IReadOnlyList<string> options, bool interactable = true) { Capture(label); return selected; }

        public float Slider(string label, float value, float min, float max, string format = "F2", string unit = "", float step = 0f, bool interactable = true) { Capture(label); return value; }

        public void ProgressBar(float fraction) => Clear();

        public string TextField(string text, int maxLength, Func<string, string>? normalize = null) { Clear(); return text; }

        public string MaskedField(string text, int maxLength, Func<string, string>? normalize = null) { Clear(); return text; }

        public void FinishTyping() => Clear();

        public void ColorSwatch(Color color) => Clear();

        public Color ColorPicker(Color color) { Capture("Color Wheel"); return color; }

        public ControlRow Row() => default;

        public Vector2 ScrollArea(Vector2 scroll, float maximumHeight, int buttonRows, Action draw) { draw(); return scroll; }

        public void Confirm(Confirmation confirmation) => Clear();

        public void Hint(string text)
        {
            if (recent != null && recent.Help.Length == 0) recent.Help = text;
        }
    }
}
