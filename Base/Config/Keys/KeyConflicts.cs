// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine.InputSystem;
using Zetori.Player;

namespace Zetori.Base.Config.Keys
{
    internal static class KeyConflicts
    {
        private static readonly ShortcutMap<Key, KeyScope> Map = Create();

        internal static IReadOnlyList<string> Current => Map.Conflicts;

        private static ShortcutMap<Key, KeyScope> Create()
        {
            var map = new ShortcutMap<Key, KeyScope>(KeyScopes.ActiveTogether, nameOf: KeyNames.Of);
            foreach (KeyBind bind in KeyBinds.All) map.Add(bind.Label, () => bind.Entry.Value, bind.Scope);
            for (int i = 0; i < PresetKeys.SlotCount; i++)
            {
                int slot = i;
                map.Add($"Preset {slot + 1}", () => PresetKeys.PresetOf(slot) == null ? Key.None : PresetKeys.KeyOf(slot), KeyScope.Everywhere);
            }
            map.Add("Select Yourself", () => SpectatorKeys.LocalPlayerDigit, KeyScope.Everywhere);
            for (int i = 0; i < SpectatorKeys.OtherPlayerDigits.Count; i++)
            {
                Key key = SpectatorKeys.OtherPlayerDigits[i];
                map.Add($"Select Player {i + 1}", () => key, KeyScope.Everywhere);
            }
            return map;
        }
    }
}
