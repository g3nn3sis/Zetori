// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine.InputSystem;

namespace Zetori.Base.Config
{
    internal static class PresetKeys
    {
        internal const int SlotCount = 4;

        private static readonly PresetShortcuts<Key> Store = new PresetShortcuts<Key>(
            DataFolders.PresetKeys, SlotCount, error => Log.Exception(error, "Accessing preset keys failed"));

        internal static string? PresetOf(int slot) => Store.PresetOf(slot);

        internal static Key KeyOf(int slot) => Store.KeyOf(slot);

        internal static void SetPreset(int slot, string? name) => Store.SetPreset(slot, name);

        internal static void SetKey(int slot, Key key) => Store.SetKey(slot, key);

        internal static int? FreeSlot() => Store.FreeSlot();

        internal static string? Pressed() => Store.Pressed(CasterConfig.KeyPressed);

        internal static void Renamed(string name, string newName) => Store.Renamed(name, newName);

        internal static void Removed(string name) => Store.Removed(name);
    }
}
