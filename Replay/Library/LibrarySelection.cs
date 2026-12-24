// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal sealed class LibrarySelection
    {
        private readonly HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        internal string? Anchor { get; private set; }
        internal int Count => names.Count;
        internal IReadOnlyCollection<string> Names => names;

        internal bool Contains(string name) => names.Contains(name);

        internal void Select(string name)
        {
            names.Clear();
            names.Add(name);
            Anchor = name;
        }

        internal void Toggle(string name)
        {
            if (!names.Remove(name)) names.Add(name);
            Anchor = name;
        }

        internal void SelectRange(string name, IReadOnlyList<ReplayEntry> visible)
        {
            int from = Anchor == null ? -1 : IndexOf(visible, Anchor);
            int to = IndexOf(visible, name);
            if (from < 0 || to < 0)
            {
                Select(name);
                return;
            }
            names.Clear();
            for (int i = Math.Min(from, to); i <= Math.Max(from, to); i++) names.Add(visible[i].Name);
        }

        internal void SelectAll(IReadOnlyList<ReplayEntry> visible)
        {
            names.Clear();
            for (int i = 0; i < visible.Count; i++) names.Add(visible[i].Name);
        }

        internal void Clear()
        {
            names.Clear();
            Anchor = null;
        }

        internal void Prune(IReadOnlyList<ReplayEntry> existing)
        {
            var present = new HashSet<string>(existing.Select(entry => entry.Name), StringComparer.OrdinalIgnoreCase);
            names.IntersectWith(present);
            if (Anchor != null && !present.Contains(Anchor)) Anchor = null;
        }

        internal void Rename(string name, string newName)
        {
            if (names.Remove(name)) names.Add(newName);
            if (string.Equals(Anchor, name, StringComparison.OrdinalIgnoreCase)) Anchor = newName;
        }

        private static int IndexOf(IReadOnlyList<ReplayEntry> visible, string name)
        {
            for (int i = 0; i < visible.Count; i++)
                if (string.Equals(visible[i].Name, name, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }
    }
}
