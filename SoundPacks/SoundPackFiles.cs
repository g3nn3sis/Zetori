// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.SoundPacks
{
    internal static class SoundPackFiles
    {
        internal const string Original = "Original sounds";
        internal const string Arcade = "Zetori Arcade";
        internal const long MaxFileBytes = 8 * 1024 * 1024;

        private static readonly string[] Extensions = { ".wav", ".ogg", ".mp3" };
        private static readonly PackCue[] Cues = (PackCue[])Enum.GetValues(typeof(PackCue));

        internal static string[] Discover(string root)
        {
            DirectoryInfo directory = Directory.CreateDirectory(root);
            return new[] { Original, Arcade }.Concat(directory.EnumerateDirectories()
                .Where(folder => !IsLink(folder) && Custom(folder.Name))
                .Select(folder => folder.Name)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)).ToArray();
        }

        internal static int Selection(string[] names, string name) =>
            name.Length == 0 ? 0 : Array.FindIndex(names, item => Same(item, name));

        internal static IEnumerable<(PackCue Cue, string File)> Read(string root, string name)
        {
            if (!Custom(name)) yield break;
            DirectoryInfo? directory = new DirectoryInfo(root).EnumerateDirectories()
                .FirstOrDefault(folder => Same(folder.Name, name) && !IsLink(folder));
            if (directory == null) yield break;
            foreach (PackCue cue in Cues)
            {
                foreach (string extension in Extensions)
                {
                    var file = new FileInfo(Path.Combine(directory.FullName, cue + extension));
                    if (!file.Exists || IsLink(file)) continue;
                    yield return (cue, file.FullName);
                    break;
                }
            }
        }

        private static bool Custom(string name) =>
            name.Length > 0 && name == name.Trim() && !Same(name, Original) && !Same(name, Arcade);

        private static bool IsLink(FileSystemInfo item) => (item.Attributes & FileAttributes.ReparsePoint) != 0;

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
