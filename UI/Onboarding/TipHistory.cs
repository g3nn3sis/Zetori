// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;

namespace Zetori.UI.Onboarding
{
    internal sealed class TipHistory
    {
        private readonly string path;
        private readonly Action<Exception, string>? error;
        private readonly HashSet<string> lines = new HashSet<string>(StringComparer.Ordinal);
        private bool loaded;

        public TipHistory(string path, Action<Exception, string>? error = null)
        {
            this.path = Path.GetFullPath(path);
            this.error = error;
        }

        public bool Contains(string line) => Has(line);

        public void Add(string line) => Set(line, true);

        public void AddAll(IEnumerable<string> newLines)
        {
            EnsureLoaded();
            bool changed = false;
            foreach (string line in newLines) changed |= lines.Add(line);
            if (changed) Save();
        }

        private bool Has(string line)
        {
            EnsureLoaded();
            return lines.Contains(line);
        }

        public void Set(string line, bool present)
        {
            if (Has(line) == present) return;
            if (present) lines.Add(line);
            else lines.Remove(line);
            Save();
        }

        private void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (!File.Exists(path)) return;
                foreach (string line in File.ReadAllLines(path))
                    if (line.Trim().Length > 0) lines.Add(line.Trim());
            }
            catch (Exception e) when (error != null) { error(e, "Reading the tips already seen failed"); }
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                AtomicFile.WriteAllLines(path, lines.OrderBy(line => line, StringComparer.Ordinal));
            }
            catch (Exception e) when (error != null) { error(e, "Saving the tips already seen failed"); }
        }
    }
}
