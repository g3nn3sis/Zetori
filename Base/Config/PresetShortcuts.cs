// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;

namespace Zetori.Base.Config
{
    internal sealed class PresetShortcuts<TKey> where TKey : struct, Enum
    {
        private readonly string path;
        private readonly Action<Exception>? error;
        public int SlotCount => keys.Length;

        public PresetShortcuts(string path, int slotCount, Action<Exception>? error = null)
        {
            this.path = Path.GetFullPath(path);
            this.error = error;
            if (slotCount < 1) throw new ArgumentOutOfRangeException(nameof(slotCount));
            names = new string?[slotCount];
            keys = new TKey[slotCount];
        }

        private const char Separator = '=';

        private readonly string?[] names;
        private readonly TKey[] keys;
        private bool loaded;

        public string? PresetOf(int slot)
        {
            EnsureLoaded();
            return names[slot];
        }

        public TKey KeyOf(int slot)
        {
            EnsureLoaded();
            return keys[slot];
        }

        public void SetPreset(int slot, string? name)
        {
            EnsureLoaded();
            names[slot] = name;
            Save();
        }

        public void SetKey(int slot, TKey key)
        {
            EnsureLoaded();
            keys[slot] = key;
            Save();
        }

        public int? FreeSlot()
        {
            EnsureLoaded();
            int empty = Array.IndexOf(names, null);
            if (empty < 0) empty = Array.IndexOf(keys, default);
            return empty < 0 ? (int?)null : empty;
        }

        public string? Pressed(Func<TKey, bool> pressed)
        {
            EnsureLoaded();
            for (int slot = 0; slot < SlotCount; slot++)
                if (names[slot] != null && pressed(keys[slot])) return names[slot];
            return null;
        }

        public void Renamed(string name, string newName) => Replace(name, newName);

        public void Removed(string name) => Replace(name, null);

        private void Replace(string name, string? replacement)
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

        private void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (!File.Exists(path)) return;
                foreach (string line in File.ReadAllLines(path)) ReadLine(line);
            }
            catch (Exception e) when (error != null) { error(e); }
        }

        private void ReadLine(string line)
        {
            string[] parts = line.Split(new[] { Separator }, 3);
            if (parts.Length != 3 || !int.TryParse(parts[0].Trim(), out int number) || number < 1 || number > SlotCount) return;
            int slot = number - 1;
            if (Enum.TryParse(parts[1].Trim(), out TKey key)) keys[slot] = key;
            string name = parts[2].Trim();
            names[slot] = name.Length > 0 ? name : null;
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                AtomicFile.WriteAllLines(path, Enumerable.Range(0, SlotCount).Select(slot => $"{slot + 1}{Separator}{keys[slot]}{Separator}{names[slot]}"));
            }
            catch (Exception e) when (error != null) { error(e); }
        }
    }
}
