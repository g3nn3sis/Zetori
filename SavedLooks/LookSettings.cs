// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;

namespace Zetori.SavedLooks
{
    internal sealed class LookSettings
    {
        private readonly ConfigEntryBase[] entries;

        internal LookSettings(IEnumerable<ConfigEntryBase> entries)
        {
            this.entries = entries.ToArray();
            Keys = new HashSet<(string Section, string Key)>(this.entries.Select(KeyOf));
        }

        internal HashSet<(string Section, string Key)> Keys { get; }

        internal string Serialize() => ConfigFormat.Serialize(entries);

        internal void Apply(string text)
        {
            Dictionary<(string Section, string Key), string> stored = ConfigFormat.StoredValues(text);
            if (!entries.Any(entry => stored.ContainsKey(KeyOf(entry)))) throw new InvalidDataException("Not a Zetori look.");
            foreach (ConfigEntryBase entry in entries)
            {
                if (stored.TryGetValue(KeyOf(entry), out string value)) entry.SetSerializedValue(value);
                else entry.BoxedValue = entry.DefaultValue;
            }
        }

        internal string AddTo(string preset) => preset + Environment.NewLine + Serialize();

        private static (string Section, string Key) KeyOf(ConfigEntryBase entry) => (entry.Definition.Section, entry.Definition.Key);
    }
}
