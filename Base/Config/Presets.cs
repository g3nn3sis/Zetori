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

        private static readonly DiskChangeCheck folder = new DiskChangeCheck(() => DataFolders.Configs);

        internal static string? Directory => DataFolders.Configs;

        internal static FileImport<string> Importer { get; } = new FileImport<string>("Import Preset", "Zetori presets", Extension, Import, name => $"preset '{name}'");

        internal static bool ChangedOnDisk() => folder.Changed();

        internal static bool IsReserved(string name) => string.Equals(name, DataFolders.DefaultConfigName, StringComparison.OrdinalIgnoreCase);

        internal static string[] Names()
        {
            string? dir = Directory;
            if (dir == null || !System.IO.Directory.Exists(dir)) return Array.Empty<string>();
            try
            {
                string[] names = System.IO.Directory.GetFiles(dir, "*" + Extension)
                    .Select(Path.GetFileNameWithoutExtension)
                    .Where(n => !IsReserved(n))
                    .ToArray();
                Array.Sort(names, StringComparer.OrdinalIgnoreCase);
                return names;
            }
            catch (Exception e)
            {
                Log.Exception(e, "Listing presets failed");
                return Array.Empty<string>();
            }
        }

        internal static bool Save(string rawName)
        {
            string name = Sanitize(rawName);
            string? dir = Directory;
            string? live = CasterConfig.ConfigFilePath;
            if (name.Length == 0 || IsReserved(name) || dir == null || live == null) return false;
            try
            {
                CasterConfig.ForceSave();
                System.IO.Directory.CreateDirectory(dir);
                File.Copy(live, Path.Combine(dir, name + Extension), true);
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
            string? dir = Directory;
            string? live = CasterConfig.ConfigFilePath;
            if (dir == null || live == null) return false;
            string path = Path.Combine(dir, name + Extension);
            if (!File.Exists(path)) return false;
            try
            {
                File.WriteAllText(live, ConfigFormat.StripComments(File.ReadAllText(path)));
                CasterConfig.Reload();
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
            string? dir = Directory;
            if (dir == null || newName.Length == 0 || IsReserved(name) || IsReserved(newName)) return false;
            if (newName == name) return true;
            string source = Path.Combine(dir, name + Extension);
            string target = Path.Combine(dir, newName + Extension);
            try
            {
                if (!File.Exists(source)) return false;
                if (!string.Equals(newName, name, StringComparison.OrdinalIgnoreCase) && File.Exists(target)) return false;
                File.Move(source, target);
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
            string? dir = Directory;
            if (dir == null || IsReserved(name)) return;
            string path = Path.Combine(dir, name + Extension);
            try
            {
                if (File.Exists(path)) File.Delete(path);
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
            if (!ConfigFormat.StoredKeys(File.ReadAllText(source)).Any(CasterConfig.IsBound)) throw new InvalidDataException("Not a Zetori preset.");
            string folder = DataFolders.Configs;
            string name = Path.GetFileNameWithoutExtension(source);
            if (ImportedFile.IsIn(source, folder))
            {
                if (IsReserved(name)) throw new InvalidDataException("The Default settings file is not a preset.");
                return name;
            }
            string sanitized = Sanitize(name);
            if (sanitized.Length == 0 || IsReserved(sanitized)) sanitized = ImportedName;
            string imported = ImportedFile.MoveInto(source, folder, sanitized, Extension, (original, copy) => $"{original} {copy}");
            Log.Info($"Imported preset '{imported}' from '{source}'.");
            return imported;
        }

        internal static string Sanitize(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;
            var builder = new System.Text.StringBuilder(name.Length);
            foreach (char c in name.Trim())
                if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_') builder.Append(c);
            return builder.ToString().Trim();
        }
    }
}
