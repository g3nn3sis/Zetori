// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;

namespace Zetori.Base.Config
{
    internal sealed class PresetSelection<TProfile> where TProfile : struct, Enum
    {
        private readonly string path;
        private readonly Action<Exception>? error;

        public PresetSelection(string path, Action<Exception>? error = null)
        {
            this.path = Path.GetFullPath(path);
            this.error = error;
        }

        private const char Separator = '=';

        private readonly Dictionary<TProfile, string> Selected = new Dictionary<TProfile, string>();
        private bool loaded;

        public string? Get(TProfile platform)
        {
            EnsureLoaded();
            return Selected.TryGetValue(platform, out string? name) ? name : null;
        }

        public void Set(TProfile platform, string? name)
        {
            EnsureLoaded();
            if (name == null) Selected.Remove(platform);
            else Selected[platform] = name;
            Save();
        }

        public void Renamed(string name, string newName) => Replace(name, newName);

        public void Removed(string name) => Replace(name, null);

        private void Replace(string name, string? replacement)
        {
            EnsureLoaded();
            bool changed = false;
            foreach (TProfile platform in Selected.Keys.ToArray())
            {
                if (!string.Equals(Selected[platform], name, StringComparison.OrdinalIgnoreCase)) continue;
                if (replacement == null) Selected.Remove(platform);
                else Selected[platform] = replacement;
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
            int separator = line.IndexOf(Separator);
            if (separator <= 0) return;
            string name = line.Substring(separator + 1).Trim();
            if (name.Length > 0 && Enum.TryParse(line.Substring(0, separator).Trim(), out TProfile platform))
                Selected[platform] = name;
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                AtomicFile.WriteAllLines(path, Selected.Select(pair => $"{pair.Key}{Separator}{pair.Value}"));
            }
            catch (Exception e) when (error != null) { error(e); }
        }
    }
}
