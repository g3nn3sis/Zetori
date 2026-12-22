// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base.Config.Keys
{
    internal sealed class ShortcutMap<TKey, TScope> where TKey : struct, Enum
    {
        private readonly List<(string Label, Func<TKey> Read, TScope Scope)> entries = new List<(string, Func<TKey>, TScope)>();
        private readonly Func<TScope, TScope, bool> overlaps;
        private readonly TKey unbound;
        private readonly Func<TKey, string> nameOf;
        private TKey[] checkedKeys = Array.Empty<TKey>();
        private string[] conflicts = Array.Empty<string>();

        public ShortcutMap(Func<TScope, TScope, bool> overlaps, TKey unbound = default, Func<TKey, string>? nameOf = null)
        {
            this.overlaps = overlaps ?? throw new ArgumentNullException(nameof(overlaps));
            this.unbound = unbound;
            this.nameOf = nameOf ?? (key => key.ToString());
        }

        public void Add(string label, Func<TKey> read, TScope scope) =>
            entries.Add((label, read ?? throw new ArgumentNullException(nameof(read)), scope));

        public IReadOnlyList<string> Conflicts
        {
            get
            {
                bool changed = checkedKeys.Length != entries.Count;
                if (changed) checkedKeys = new TKey[entries.Count];
                for (int i = 0; i < entries.Count; i++)
                {
                    TKey current = entries[i].Read();
                    if (EqualityComparer<TKey>.Default.Equals(checkedKeys[i], current)) continue;
                    checkedKeys[i] = current;
                    changed = true;
                }
                if (changed) conflicts = FindConflicts();
                return conflicts;
            }
        }

        private string[] FindConflicts()
        {
            var found = new List<string>();
            var reported = new HashSet<TKey> { unbound };
            for (int first = 0; first < entries.Count; first++)
            {
                TKey key = checkedKeys[first];
                if (!reported.Add(key)) continue;
                var labels = new List<string>();
                for (int i = first; i < entries.Count; i++)
                {
                    if (!EqualityComparer<TKey>.Default.Equals(key, checkedKeys[i])) continue;
                    for (int j = first; j < entries.Count; j++)
                    {
                        if (i == j || !EqualityComparer<TKey>.Default.Equals(key, checkedKeys[j])) continue;
                        if (!overlaps(entries[i].Scope, entries[j].Scope)) continue;
                        labels.Add(entries[i].Label);
                        break;
                    }
                }
                if (labels.Count > 1) found.Add($"{nameOf(key)}: {string.Join(", ", labels)}");
            }
            return found.ToArray();
        }
    }
}
