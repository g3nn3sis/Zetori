// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;
using Zetori.Shared.Importing;
using Zetori.UI.Toasts;

namespace Zetori.Base.Config
{
    internal static class Presets
    {
        private const string Extension = DataFolders.ConfigExtension;
        private const string ImportedName = "Imported Preset";

        private static readonly PresetStore Store = PresetCatalog.At(DataFolders.Configs);

        internal static FileImport<string> Importer { get; } = new FileImport<string>("Import Preset", "Zetori presets", Extension, Import, name => $"preset '{name}'");

        internal static DiskChangeCheck WatchFolder() => new DiskChangeCheck(() => DataFolders.Configs);

        internal static string[] Names()
        {
            try { return Store.Names(); }
            catch (Exception e)
            {
                Log.Exception(e, "Listing presets failed");
                return Array.Empty<string>();
            }
        }

        internal static DateTime SavedAt(string name)
        {
            try { return File.GetLastWriteTime(Store.PathOf(name)); }
            catch (Exception e)
            {
                Log.ExceptionOnce("preset-date", e, "Reading when a preset was saved failed");
                return default;
            }
        }

        internal static bool Save(string rawName)
        {
            string name = Sanitize(rawName);
            if (!Store.IsPreset(name)) return false;
            try
            {
                string snapshot = CasterConfig.SavePresetSnapshot();
                Store.Save(name, snapshot);
                Log.Info($"Saved preset '{name}'.");
                Toast.Show(ToastTopic.Presets, $"Preset saved: {name}", ToastKind.Success);
                return true;
            }
            catch (Exception e)
            {
                Log.Exception(e, $"Saving preset '{name}' failed");
                Toast.Show(ToastTopic.Presets, $"Could not save preset {name}", ToastKind.Warning);
                return false;
            }
        }

        internal static bool Load(string name)
        {
            if (!LoadQuietly(name))
            {
                Toast.Show(ToastTopic.Presets, $"Could not load preset {name}", ToastKind.Warning);
                return false;
            }
            Toast.Show(ToastTopic.Presets, $"Preset loaded: {name}", ToastKind.Success);
            return true;
        }

        private static bool LoadQuietly(string name)
        {
            if (!Store.IsPreset(name)) return false;
            string path = Store.PathOf(name);
            if (!File.Exists(path)) return false;
            try
            {
                CasterConfig.ApplyPreset(path);
                Log.Info($"Loaded preset '{name}'.");
                return true;
            }
            catch (Exception e)
            {
                Log.Exception(e, $"Loading preset '{name}' failed");
                return false;
            }
        }

        internal static bool LoadDefault(PresetPlatform platform)
        {
            string? name = PresetDefaults.Get(platform);
            if (name == null) return false;
            if (LoadQuietly(name)) return true;
            Log.Warning($"The default {platform} preset '{name}' could not be loaded.");
            return false;
        }

        internal static bool Rename(string name, string rawNewName)
        {
            string newName = Sanitize(rawNewName);
            if (!Store.IsPreset(name) || !Store.IsPreset(newName)) return false;
            if (newName == name) return true;
            try
            {
                if (!Store.Rename(name, newName)) return false;
                PresetDefaults.Renamed(name, newName);
                PresetKeys.Renamed(name, newName);
                Log.Info($"Renamed preset '{name}' to '{newName}'.");
                return true;
            }
            catch (Exception e)
            {
                Log.Exception(e, $"Renaming preset '{name}' failed");
                return false;
            }
        }

        internal static void Delete(string name)
        {
            if (!Store.IsPreset(name)) return;
            try
            {
                Store.Delete(name);
                PresetDefaults.Removed(name);
                PresetKeys.Removed(name);
                Log.Info($"Deleted preset '{name}'.");
                Toast.Show(ToastTopic.Presets, $"Preset deleted: {name}");
            }
            catch (Exception e)
            {
                Log.Exception(e, $"Deleting preset '{name}' failed");
            }
        }

        private static string Import(string source)
        {
            ImportedFile.RequireExtension(source, Extension);
            CasterConfig.ReadPreset(source);
            string folder = DataFolders.Configs;
            string name = Path.GetFileNameWithoutExtension(source);
            if (ImportedFile.IsIn(source, folder))
            {
                if (!Store.IsPreset(name)) throw new InvalidDataException("The Default settings file is not a preset.");
                return name;
            }
            string sanitized = Sanitize(name);
            if (!Store.IsPreset(sanitized)) sanitized = ImportedName;
            string imported = ImportedFile.MoveInto(source, folder, sanitized, Extension, (original, copy) => $"{original} {copy}");
            Log.Info($"Imported preset '{imported}' from '{source}'.");
            return imported;
        }

        internal static string Sanitize(string name) => PresetStore.Sanitize(name);

        internal static string Typed(string name) => PresetStore.Typed(name);

        internal static string Typed(string before, string now) => now == before ? before : Typed(now);
    }
}
