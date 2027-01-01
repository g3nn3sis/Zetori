// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;

namespace Zetori.Base.Config
{
    internal sealed class PresetStore
    {
        private static readonly char[] InvalidCharacters = Path.GetInvalidFileNameChars();
        private readonly string folder;
        private readonly string extension;
        private readonly string reserved;

        public PresetStore(string folder, string extension = ".cfg", string reserved = "Default")
        {
            if (extension.Length < 2 || extension[0] != '.' || extension.IndexOfAny(InvalidCharacters) >= 0 ||
                extension.IndexOf('.', 1) >= 0) throw new ArgumentException("Invalid file extension.", nameof(extension));
            this.folder = Path.GetFullPath(folder);
            this.extension = extension;
            this.reserved = reserved;
        }

        public IEnumerable<string> ConfigFiles()
        {
            if (!Directory.Exists(folder)) return Array.Empty<string>();
            return Directory.GetFiles(folder, "*" + extension)
                .Where(path => string.Equals(Path.GetExtension(path), extension, StringComparison.OrdinalIgnoreCase));
        }

        public bool IsPreset(string name) => IsAllowed(name, reserved);

        public static bool IsAllowed(string name, string reserved) =>
            !string.IsNullOrWhiteSpace(name) && name.IndexOfAny(InvalidCharacters) < 0 &&
            name != "." && name != ".." && !string.Equals(name, reserved, StringComparison.OrdinalIgnoreCase);

        public string[] Names() => ConfigFiles()
            .Select(Path.GetFileNameWithoutExtension)
            .Where(IsPreset)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        public string PathOf(string name)
        {
            if (!IsPreset(name)) throw new ArgumentException("Invalid or reserved preset name.", nameof(name));
            return Path.Combine(folder, name + extension);
        }

        public void Save(string name, string snapshot)
        {
            string path = PathOf(name);
            Directory.CreateDirectory(folder);
            AtomicFile.WriteAllText(path, snapshot);
        }

        public string Read(string name) => File.ReadAllText(PathOf(name));

        public bool Rename(string name, string newName)
        {
            string source = PathOf(name);
            string target = PathOf(newName);
            if (!File.Exists(source)) return false;
            if (name == newName) return true;
            if (!string.Equals(newName, name, StringComparison.OrdinalIgnoreCase) && File.Exists(target)) return false;
            File.Move(source, target);
            return true;
        }

        public void Delete(string name) => File.Delete(PathOf(name));

        public static string Sanitize(string name) => Typed(name).TrimEnd();

        public static string Typed(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;
            var builder = new System.Text.StringBuilder(name.Length);
            foreach (char c in name)
                if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_') builder.Append(c);
            return builder.ToString().TrimStart();
        }

        public static string? Step(string[] names, string? current, int step)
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
