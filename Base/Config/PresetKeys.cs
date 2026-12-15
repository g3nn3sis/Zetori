// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;
using UnityEngine.InputSystem;

namespace Zetori.Base.Config
{
    internal static class PresetKeys
    {
        internal const int SlotCount = 4;

        private const char Separator = '=';

        private static readonly string?[] names = new string?[SlotCount];
        private static readonly Key[] keys = new Key[SlotCount];
        private static bool loaded;

        internal static string? PresetOf(int slot)
        {
            EnsureLoaded();
            return names[slot];
        }

        internal static Key KeyOf(int slot)
        {
            EnsureLoaded();
            return keys[slot];
        }

        internal static void SetPreset(int slot, string? name)
        {
            EnsureLoaded();
            names[slot] = name;
            Save();
        }

        internal static void SetKey(int slot, Key key)
        {
            EnsureLoaded();
            keys[slot] = key;
            Save();
        }

        internal static string? Pressed()
        {
            EnsureLoaded();
            for (int slot = 0; slot < SlotCount; slot++)
                if (names[slot] != null && CasterConfig.KeyPressed(keys[slot])) return names[slot];
            return null;
        }

        internal static void Renamed(string name, string newName) => Replace(name, newName);

        internal static void Removed(string name) => Replace(name, null);

        private static void Replace(string name, string? replacement)
        {
            EnsureLoaded();
            bool changed = false;
            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (!string.Equals(names[slot], name, StringComparison.OrdinalIgnoreCase)) continue;
                names[slot] = replacement;
                changed = true;
            }
            if (changed) Save();
        }

        private static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (!File.Exists(DataFolders.PresetKeys)) return;
                foreach (string line in File.ReadAllLines(DataFolders.PresetKeys)) ReadLine(line);
            }
            catch (Exception e) { Log.Exception(e, "Reading the preset keys failed"); }
        }

        private static void ReadLine(string line)
        {
            string[] parts = line.Split(new[] { Separator }, 3);
            if (parts.Length != 3 || !int.TryParse(parts[0].Trim(), out int number) || number < 1 || number > SlotCount) return;
            int slot = number - 1;
            if (Enum.TryParse(parts[1].Trim(), out Key key)) keys[slot] = key;
            string name = parts[2].Trim();
            names[slot] = name.Length > 0 ? name : null;
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(DataFolders.Root);
                AtomicFile.WriteAllLines(DataFolders.PresetKeys, Enumerable.Range(0, SlotCount).Select(slot => $"{slot + 1}{Separator}{keys[slot]}{Separator}{names[slot]}"));
            }
            catch (Exception e) { Log.Exception(e, "Saving the preset keys failed"); }
        }
    }
}
