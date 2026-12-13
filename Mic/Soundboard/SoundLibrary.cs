// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Shared;
using Zetori.Shared.Importing;

namespace Zetori.Mic.Soundboard
{
    internal static class SoundLibrary
    {
        private static readonly string[] Extensions = { ".wav", ".mp3", ".ogg" };
        private static readonly DiskChangeCheck folder = new DiskChangeCheck(() => DataFolders.Soundboard);
        private static string[] files = Array.Empty<string>();
        private static bool listDirty = true;

        internal static FileImport<string> Importer { get; } = new FileImport<string>("Add Sound", "Sound files", Extensions, Import, name => $"sound '{name}'");

        internal static string[] Files
        {
            get
            {
                if (!listDirty && !folder.Changed()) return files;
                listDirty = false;
                files = List();
                return files;
            }
        }

        internal static void Refresh() => listDirty = true;

        internal static string PathOf(string file) => Path.Combine(DataFolders.Soundboard, file);

        internal static string NameOf(string file) => Path.GetFileNameWithoutExtension(file);

        internal static void Delete(string file)
        {
            try
            {
                File.Delete(PathOf(file));
                Log.Info($"Deleted sound '{NameOf(file)}'.");
            }
            catch (Exception e) { Log.Exception(e, $"Deleting sound '{NameOf(file)}' failed"); }
            Refresh();
        }

        internal static void EnsureFolder()
        {
            try { Directory.CreateDirectory(DataFolders.Soundboard); }
            catch (Exception e) { Log.Exception(e, "Creating the Soundboard folder failed"); }
        }

        private static bool IsSound(string path) => Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

        private static string[] List()
        {
            try
            {
                if (!Directory.Exists(DataFolders.Soundboard)) return Array.Empty<string>();
                string[] names = Directory.GetFiles(DataFolders.Soundboard).Where(IsSound).Select(Path.GetFileName).ToArray();
                Array.Sort(names, StringComparer.OrdinalIgnoreCase);
                return names;
            }
            catch (Exception e)
            {
                Log.Exception(e, "Listing sounds failed");
                return Array.Empty<string>();
            }
        }

        private static string Import(string source)
        {
            ImportedFile.RequireExtension(source, Extensions);
            string name = NameOf(source);
            if (ImportedFile.IsIn(source, DataFolders.Soundboard)) return name;
            string imported = ImportedFile.CopyInto(source, DataFolders.Soundboard, name, Path.GetExtension(source), (original, copy) => $"{original} ({copy})");
            Log.Info($"Imported sound '{imported}' from '{source}'.");
            return imported;
        }
    }
}
