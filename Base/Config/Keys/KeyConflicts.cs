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

            internal bool Clashes(KeyUse other) => Key != Key.None && Key == other.Key && ActiveTogether(Scope, other.Scope);
        }

        private static readonly List<string> current = new List<string>();
        private static string[] checkedState = Array.Empty<string>();
        private static string[] conflicts = Array.Empty<string>();

        internal static IReadOnlyList<string> Current
        {
            get
            {
                current.Clear();
                foreach (KeyBind bind in KeyBinds.All) current.Add(bind.Entry.Value.ToString());
                for (int slot = 0; slot < PresetKeys.SlotCount; slot++)
                    current.Add($"{PresetKeys.KeyOf(slot)}/{PresetKeys.PresetOf(slot) != null}");
                if (current.SequenceEqual(checkedState)) return conflicts;
                checkedState = current.ToArray();
                conflicts = Find(Uses());
                return conflicts;
            }
        }

        private static List<KeyUse> Uses()
        {
            var uses = KeyBinds.All.Select(bind => new KeyUse(bind.Label, bind.Entry.Value, bind.Scope)).ToList();
            for (int slot = 0; slot < PresetKeys.SlotCount; slot++)
                if (PresetKeys.PresetOf(slot) != null) uses.Add(new KeyUse($"Preset {slot + 1}", PresetKeys.KeyOf(slot), KeyScope.Everywhere));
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

        private static bool ActiveTogether(KeyScope a, KeyScope b) =>
            !(a == KeyScope.SpectatorCamera && b == KeyScope.WebCamera) && !(a == KeyScope.WebCamera && b == KeyScope.SpectatorCamera);
    }
}
