// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Importing
{
    internal static class ImportedFile
    {
        internal static void RequireExtension(string path, string extension) => RequireExtension(path, new[] { extension });

        internal static void RequireExtension(string path, IReadOnlyList<string> extensions)
        {
            if (!extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException($"Only {string.Join(", ", extensions)} files can be imported.");
        }

        internal static bool IsIn(string path, string folder) =>
            string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);

        internal static string MoveInto(string source, string folder, string name, string extension, Func<string, int, string> numbered)
        {
            string candidate = FreeName(folder, name, extension, numbered);
            File.Move(source, Path.Combine(folder, candidate + extension));
            return candidate;
        }

        internal static string CopyInto(string source, string folder, string name, string extension, Func<string, int, string> numbered)
        {
            string candidate = FreeName(folder, name, extension, numbered);
            File.Copy(source, Path.Combine(folder, candidate + extension));
            return candidate;
        }

        private static string FreeName(string folder, string name, string extension, Func<string, int, string> numbered)
        {
            Directory.CreateDirectory(folder);
            string candidate = name;
            for (int copy = 2; File.Exists(Path.Combine(folder, candidate + extension)); copy++) candidate = numbered(name, copy);
            return candidate;
        }
    }
}
