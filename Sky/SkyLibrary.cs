// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Shared;
using Zetori.Shared.Importing;
using Zetori.Sky.Rendering;

namespace Zetori.Sky
{
    internal static class SkyLibrary
    {
        private static readonly string[] Extensions = { ".jpg", ".jpeg", ".png" };
        private static readonly DiskChangeCheck changes = new DiskChangeCheck(() => DataFolders.Skies);

        private static List<SkyEntry>? all;

        internal static FileImport<string> Importer { get; } = new FileImport<string>("Add Sky", "Panorama images", Extensions, Import, name => $"sky '{name}'");

        internal static IReadOnlyList<SkyEntry> All
        {
            get
            {
                if (all == null || changes.Changed()) all = Read();
                return all;
            }
        }

        internal static SkyEntry? Find(string name)
        {
            foreach (SkyEntry entry in All)
                if (string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase)) return entry;
            return null;
        }

        internal static SkyEntry? For(SkyMoment moment, string name)
        {
            if (Find(name) is SkyEntry chosen) return chosen;
            return FirstAt(moment) ?? (moment == SkyMoment.Morning ? FirstAt(SkyMoment.Evening) : null);
        }

        private static SkyEntry? FirstAt(SkyMoment moment)
        {
            foreach (SkyEntry entry in All)
                if (entry.Embedded && entry.Moment == moment) return entry;
            return null;
        }

        private static string Import(string source)
        {
            ImportedFile.RequireExtension(source, Extensions);
            string name = Path.GetFileNameWithoutExtension(source);
            if (ImportedFile.IsIn(source, DataFolders.Skies)) return name;
            string imported = ImportedFile.CopyInto(source, DataFolders.Skies, name, Path.GetExtension(source), (original, copy) => $"{original} ({copy})");
            Log.Info($"Imported sky '{imported}'.");
            return imported;
        }

        private static List<SkyEntry> Read()
        {
            var entries = SkyCatalog.All.Where(SkyTexture.Exists).ToList();
            try
            {
                Directory.CreateDirectory(DataFolders.Skies);
                foreach (string path in Directory.GetFiles(DataFolders.Skies).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                {
                    if (Array.IndexOf(Extensions, Path.GetExtension(path).ToLowerInvariant()) < 0) continue;
                    string name = Path.GetFileNameWithoutExtension(path);
                    if (entries.Exists(entry => string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase))) continue;
                    entries.Add(new SkyEntry(name, path, SkyMoment.Day, "Your own panorama from the Skies folder.") { Embedded = false, SunLight = 0f });
                }
            }
            catch (Exception e) { Log.ExceptionOnce("sky-folder", e, "Reading the Skies folder failed"); }
            return entries;
        }
    }
}
