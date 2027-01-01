// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx;
using BepInEx.Configuration;
using Zetori.Hud;
using Zetori.Shared;
using Zetori.UI;

namespace Zetori.Base.Config
{
    internal static class ConfigStorage
    {
        private const string PreviousRootFolder = "GenneCaster";
        private const string LegacyPresetFolder = "GenneCaster-presets";

        internal static ConfigFile Open(string legacyConfigPath, BepInPlugin owner)
        {
            try
            {
                MigratePreviousRoot();
                Directory.CreateDirectory(DataFolders.Configs);
                MigrateLegacy(legacyConfigPath);
            }
            catch (Exception e) { Log.Exception(e, "Moving the old config into the Zetori folder failed"); }
            try { RenewStyles(); }
            catch (Exception e) { Log.Exception(e, "Moving the config to the current styles failed"); }
            return new ConfigFile(DataFolders.DefaultConfig, true, owner);
        }

        private static void RenewStyles()
        {
            if (!File.Exists(DataFolders.DefaultConfig)) return;
            string saved = File.ReadAllText(DataFolders.DefaultConfig);
            string renewed = FormerStyleColors.Renew(FormerHudStyles.Renew(saved, HudStyle.Glass));
            if (renewed != saved) AtomicFile.WriteAllText(DataFolders.DefaultConfig, renewed);
        }

        private static void MigratePreviousRoot()
        {
            string previous = Path.Combine(Paths.GameRootPath, PreviousRootFolder);
            if (Directory.Exists(DataFolders.Root) || !Directory.Exists(previous)) return;
            Directory.Move(previous, DataFolders.Root);
            Log.Info($"Moved {previous} to {DataFolders.Root}.");
        }

        private static void MigrateLegacy(string legacyConfigPath)
        {
            if (!File.Exists(DataFolders.DefaultConfig) && File.Exists(legacyConfigPath))
            {
                File.Move(legacyConfigPath, DataFolders.DefaultConfig);
                Log.Info($"Moved the config to {DataFolders.DefaultConfig}.");
            }
            string? legacyFolder = Path.GetDirectoryName(legacyConfigPath);
            string presets = legacyFolder != null ? Path.Combine(legacyFolder, LegacyPresetFolder) : string.Empty;
            if (presets.Length == 0 || !Directory.Exists(presets)) return;
            foreach (string preset in PresetCatalog.ConfigFiles(presets))
            {
                string destination = Path.Combine(DataFolders.Configs, Path.GetFileName(preset));
                if (!PresetCatalog.IsPreset(Path.GetFileNameWithoutExtension(preset)) || File.Exists(destination)) continue;
                File.Move(preset, destination);
            }
            if (!Directory.EnumerateFileSystemEntries(presets).Any()) Directory.Delete(presets);
            Log.Info($"Moved presets to {DataFolders.Configs}.");
        }
    }
}
