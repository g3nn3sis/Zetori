// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine.InputSystem;

namespace Zetori.Base.Config
{
    internal static class KeyConflicts
    {
        private static Key[] checkedKeys = Array.Empty<Key>();
        private static string[] conflicts = Array.Empty<string>();

        internal static IReadOnlyList<string> Current
        {
            get
            {
                KeyBind[] binds = KeyBinds.All;
                if (Changed(binds)) conflicts = Find(binds);
                return conflicts;
            }
        }

        private static bool Changed(KeyBind[] binds)
        {
            bool changed = checkedKeys.Length != binds.Length;
            if (changed) checkedKeys = new Key[binds.Length];
            for (int i = 0; i < binds.Length; i++)
            {
                if (checkedKeys[i] == binds[i].Entry.Value) continue;
                checkedKeys[i] = binds[i].Entry.Value;
                changed = true;
            }
            return changed;
        }

        private static string[] Find(KeyBind[] binds)
        {
            var found = new List<string>();
            var reported = new HashSet<Key>();
            for (int i = 0; i < binds.Length; i++)
            {
                Key key = binds[i].Entry.Value;
                if (reported.Contains(key)) continue;
                List<string> sharing = Sharing(binds, i);
                if (sharing.Count < 2) continue;
                reported.Add(key);
                found.Add($"{key}: {string.Join(", ", sharing)}");
            }
            return found.ToArray();
        }

        private static List<string> Sharing(KeyBind[] binds, int first)
        {
            var labels = new List<string>();
            for (int i = first; i < binds.Length; i++)
            {
                bool clashes = false;
                for (int j = first; j < binds.Length && !clashes; j++)
                    clashes = i != j && binds[i].SharesKeyWith(binds[j]);
                if (clashes) labels.Add(binds[i].Label);
            }
            return labels;
        }
    }
}
