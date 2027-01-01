// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;
using Zetori.UI;

namespace Zetori.Base.Config
{
    internal static class ConfigCleanup
    {
        internal static void RemoveUnusedSettings(HashSet<(string Section, string Key)> known)
        {
            foreach (string path in PresetCatalog.ConfigFiles(DataFolders.Configs))
            {
                try { RemoveUnusedSettings(path, known); }
                catch (Exception e) { Log.Exception(e, $"Removing unused settings from {Path.GetFileName(path)} failed"); }
            }
        }

        private static void RemoveUnusedSettings(string path, HashSet<(string Section, string Key)> known)
        {
            string text = FormerStyleColors.Renew(File.ReadAllText(path));
            int unused = ConfigFormat.StoredKeys(text).Count(key => !known.Contains(key));
            if (unused == 0) return;
            AtomicFile.WriteAllText(path, ConfigFormat.KeepKeys(text, known));
            Log.Info($"Removed {unused} unused {(unused == 1 ? "setting" : "settings")} from {Path.GetFileName(path)}.");
        }
    }
}
