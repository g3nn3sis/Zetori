// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine.InputSystem;

namespace Zetori.Base.Config.Keys
{
    internal static class KeyConflicts
    {
        private readonly struct KeyUse
        {
            internal readonly string Label;
            internal readonly Key Key;
            internal readonly KeyScope Scope;

            internal KeyUse(string label, Key key, KeyScope scope)
            {
                Label = label;
                Key = key;
                Scope = scope;
            }

            internal bool Clashes(KeyUse other) => Key != Key.None && Key == other.Key && KeyScopes.ActiveTogether(Scope, other.Scope);
        }

        private static Key[] checkedKeys = Array.Empty<Key>();
        private static string[] conflicts = Array.Empty<string>();

        internal static IReadOnlyList<string> Current
        {
            get
            {
                KeyBind[] binds = KeyBinds.All;
                int count = binds.Length + PresetKeys.SlotCount;
                bool changed = checkedKeys.Length != count;
                if (changed) checkedKeys = new Key[count];
                for (int i = 0; i < binds.Length; i++)
                    changed |= UpdateKey(i, binds[i].Entry.Value);
                for (int slot = 0; slot < PresetKeys.SlotCount; slot++)
                    changed |= UpdateKey(binds.Length + slot, PresetKeys.PresetOf(slot) != null ? PresetKeys.KeyOf(slot) : Key.None);
                if (changed) conflicts = Find(Uses(binds));
                return conflicts;
            }
        }

        private static bool UpdateKey(int index, Key key)
        {
            if (checkedKeys[index] == key) return false;
            checkedKeys[index] = key;
            return true;
        }

        private static List<KeyUse> Uses(KeyBind[] binds)
        {
            var uses = new List<KeyUse>(checkedKeys.Length);
            for (int i = 0; i < binds.Length; i++)
                uses.Add(new KeyUse(binds[i].Label, checkedKeys[i], binds[i].Scope));
            for (int slot = 0; slot < PresetKeys.SlotCount; slot++)
            {
                Key key = checkedKeys[binds.Length + slot];
                if (key != Key.None) uses.Add(new KeyUse($"Preset {slot + 1}", key, KeyScope.Everywhere));
            }
            return uses;
        }

        private static string[] Find(List<KeyUse> uses)
        {
            var found = new List<string>();
            var reported = new HashSet<Key>();
            for (int i = 0; i < uses.Count; i++)
            {
                Key key = uses[i].Key;
                if (key == Key.None || reported.Contains(key)) continue;
                List<string> sharing = Sharing(uses, i);
                if (sharing.Count < 2) continue;
                reported.Add(key);
                found.Add($"{key}: {string.Join(", ", sharing)}");
            }
            return found.ToArray();
        }

        private static List<string> Sharing(List<KeyUse> uses, int first)
        {
            var labels = new List<string>();
            Key key = uses[first].Key;
            for (int i = first; i < uses.Count; i++)
            {
                if (uses[i].Key != key) continue;
                bool clashes = false;
                for (int j = first; j < uses.Count && !clashes; j++)
                    clashes = i != j && uses[j].Key == key && uses[i].Clashes(uses[j]);
                if (clashes) labels.Add(uses[i].Label);
            }
            return labels;
        }
    }
}
