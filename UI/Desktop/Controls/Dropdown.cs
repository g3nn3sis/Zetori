// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Controls
{
    internal sealed class Dropdown
    {
        private string filter = string.Empty;
        private bool expanded;
        private Vector2 scroll;

        private static readonly GUILayoutOption[] ListHeight = { GUILayout.MaxHeight(160f) };

        public int Draw(string label, IReadOnlyList<string> options, int selected, bool searchable = true)
        {
            if (!Begin(label, searchable)) return selected;
            for (int i = 0; i < options.Count; i++)
            {
                if (!Matches(options[i])) continue;
                if (GUILayout.Toggle(i == selected, options[i], GUI.skin.button) != (i == selected))
                {
                    selected = i;
                    expanded = false;
                    GUI.FocusControl(null);
                }
            }
            GUILayout.EndScrollView();
            return selected;
        }

        public bool DrawMultiple(string label, IReadOnlyList<string> options, ISet<int> selected, bool searchable = true)
        {
            if (!Begin(label, searchable)) return false;
            bool changed = false;
            for (int i = 0; i < options.Count; i++)
            {
                if (!Matches(options[i])) continue;
                bool current = selected.Contains(i);
                if (GUILayout.Toggle(current, options[i]) == current) continue;
                if (current) selected.Remove(i);
                else selected.Add(i);
                changed = true;
            }
            GUILayout.EndScrollView();
            return changed;
        }

        private bool Begin(string label, bool searchable)
        {
            if (GUILayout.Button(label))
            {
                expanded = !expanded;
                filter = string.Empty;
                scroll = Vector2.zero;
                GUI.FocusControl(null);
            }
            if (!expanded) return false;
            if (searchable)
            {
                string next = GUILayout.TextField(filter, 128);
                if (next != filter) scroll = Vector2.zero;
                filter = next;
            }
            else filter = string.Empty;
            scroll = GUILayout.BeginScrollView(scroll, ListHeight);
            return true;
        }

        private bool Matches(string value) => value.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
