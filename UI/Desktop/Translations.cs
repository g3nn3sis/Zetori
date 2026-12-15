// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop
{
    internal sealed class Translations
    {
        private readonly Dictionary<string, IReadOnlyDictionary<string, string>> languages =
            new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public string Language { get; set; } = System.Globalization.CultureInfo.CurrentUICulture.Name;

        public void Register(string language, IReadOnlyDictionary<string, string> entries) =>
            languages[language] = entries ?? throw new ArgumentNullException(nameof(entries));

        public string this[string key]
        {
            get
            {
                if (languages.TryGetValue(Language, out var entries) && entries.TryGetValue(key, out string translated))
                    return translated;
                return key;
            }
        }
    }
}
