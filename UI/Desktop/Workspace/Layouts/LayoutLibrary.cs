// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Layouts
{
    internal sealed class LayoutLibrary
    {
        private readonly DockUI dock;
        private readonly string folder;
        private Dictionary<string, string>? files;
        private IReadOnlyList<string> names = Array.Empty<string>();

        internal LayoutLibrary(DockUI owner, string layoutPath)
        {
            dock = owner;
            folder = Path.GetFullPath(layoutPath) + ".layouts";
        }

        public IReadOnlyList<string> Names
        {
            get
            {
                Find();
                return names;
            }
        }

        internal bool Use(string name)
        {
            dock.CheckAlive();
            if (!Find().TryGetValue(name, out string? path)) return false;
            LayoutStore? store = null;
            bool read = Try(() =>
            {
                if (!File.Exists(path)) throw new FileNotFoundException("The layout does not exist.", path);
                store = new LayoutStore(path);
                if (store.IsEmpty) throw new InvalidDataException($"'{path}' is not a layout.");
            });
            if (read) dock.Take(store!);
            else files = null;
            return read;
        }

        internal bool Contains(string name) => Find().ContainsKey(name);

        internal bool TrySave(string name)
        {
            dock.CheckAlive();
            LayoutNames.Check(name);
            string path = Find().TryGetValue(name, out string? known) ? known : Path.Combine(folder, LayoutNames.FileName(name));
            return Try(() =>
            {
                var store = new LayoutStore(path);
                store.Clear();
                store.Name = name;
                dock.Describe(store);
                store.Save();
                files!.Remove(name);
                files.Add(name, path);
                Sort();
            });
        }

        internal bool TryDelete(string name)
        {
            dock.CheckAlive();
            if (!Find().TryGetValue(name, out string? path)) return true;
            return Try(() =>
            {
                File.Delete(path);
                files!.Remove(name);
                Sort();
            });
        }

        private Dictionary<string, string> Find()
        {
            if (files != null) return files;
            var found = files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Try(() =>
            {
                if (!Directory.Exists(folder)) return;
                foreach (string path in Directory.GetFiles(folder, "*" + LayoutNames.Extension))
                    if (LayoutStore.ReadName(path) is { } name && LayoutNames.IsUsable(name) && !found.ContainsKey(name)) found.Add(name, path);
            });
            Sort();
            return found;
        }

        private void Sort()
        {
            string[] sorted = files!.Keys.ToArray();
            Array.Sort(sorted, StringComparer.CurrentCultureIgnoreCase);
            names = sorted;
        }

        private bool Try(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                dock.ReportLayout(error);
                return false;
            }
        }
    }
}
