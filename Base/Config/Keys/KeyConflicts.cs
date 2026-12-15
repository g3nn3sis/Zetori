// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine.InputSystem;

namespace Zetori.Base.Config.Keys
{
    internal static class KeyConflicts
    {
        private static readonly ShortcutMap<Key, KeyScope> Map = Create();

        internal static IReadOnlyList<string> Current => Map.Conflicts;

        private static ShortcutMap<Key, KeyScope> Create()
        {
            var map = new ShortcutMap<Key, KeyScope>(KeyScopes.ActiveTogether);
            foreach (KeyBind bind in KeyBinds.All) map.Add(bind.Label, () => bind.Entry.Value, bind.Scope);
            for (int i = 0; i < PresetKeys.SlotCount; i++)
            {
                int slot = i;
                map.Add($"Preset {slot + 1}", () => PresetKeys.PresetOf(slot) == null ? Key.None : PresetKeys.KeyOf(slot), KeyScope.Everywhere);
            }
            return map;
        }
    }
}
