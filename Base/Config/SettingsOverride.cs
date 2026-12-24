// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.Base.Config
{
    internal sealed class SettingsOverride
    {
        private readonly List<ConfigEntryBase> entries;
        private readonly Dictionary<ConfigEntryBase, (string Before, string Applied)> changed =
            new Dictionary<ConfigEntryBase, (string Before, string Applied)>();

        internal SettingsOverride(IEnumerable<ConfigEntryBase> entries) => this.entries = entries.ToList();

        internal void Apply(string values)
        {
            Dictionary<(string Section, string Key), string> stored = ConfigFormat.StoredValues(values);
            foreach (ConfigEntryBase entry in entries)
            {
                if (!stored.TryGetValue((entry.Definition.Section, entry.Definition.Key), out string value)) continue;
                string before = entry.GetSerializedValue();
                entry.SetSerializedValue(value);
                string applied = entry.GetSerializedValue();
                if (applied != before) changed[entry] = (before, applied);
            }
        }

        internal void Restore()
        {
            foreach (KeyValuePair<ConfigEntryBase, (string Before, string Applied)> pair in changed)
                if (pair.Key.GetSerializedValue() == pair.Value.Applied) pair.Key.SetSerializedValue(pair.Value.Before);
        }

        internal string StoredValue(ConfigEntryBase entry)
        {
            string current = entry.GetSerializedValue();
            return changed.TryGetValue(entry, out (string Before, string Applied) value) && current == value.Applied ? value.Before : current;
        }
    }
}
