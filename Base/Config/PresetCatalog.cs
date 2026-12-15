// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base.Config
{
    internal static class PresetCatalog
    {
        private static readonly char[] InvalidCharacters = Path.GetInvalidFileNameChars();

        internal static IEnumerable<string> ConfigFiles(string folder)
        {
            if (!Directory.Exists(folder)) return Array.Empty<string>();
            return Directory.GetFiles(folder, "*" + DataFolders.ConfigExtension)
                .Where(path => string.Equals(Path.GetExtension(path), DataFolders.ConfigExtension, StringComparison.OrdinalIgnoreCase));
        }

        internal static bool IsPreset(string name) =>
            !string.IsNullOrWhiteSpace(name) && name.IndexOfAny(InvalidCharacters) < 0 &&
            !string.Equals(name, DataFolders.DefaultConfigName, StringComparison.OrdinalIgnoreCase);

        internal static string[] Names(string folder) => ConfigFiles(folder)
            .Select(Path.GetFileNameWithoutExtension)
            .Where(IsPreset)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        internal static string? Step(string[] names, string? current, int step)
        {
            int index = 0;
            if (current != null)
            {
                for (int i = 0; i < names.Length; i++)
                {
                    if (!string.Equals(names[i], current, StringComparison.OrdinalIgnoreCase)) continue;
                    index = i + 1;
                    break;
                }
            }
            int count = names.Length + 1;
            int next = (int)(((long)index + step) % count);
            if (next < 0) next += count;
            return next == 0 ? null : names[next - 1];
        }
    }
}
