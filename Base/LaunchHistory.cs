// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;

namespace Zetori.Base
{
    internal static class LaunchHistory
    {
        internal static bool FirstLaunch { get; private set; }
        internal static bool Updated { get; private set; }

        internal static void Record(bool returningUser)
        {
            string? previous = ReadPrevious();
            FirstLaunch = !returningUser && previous == null;
            Updated = !FirstLaunch && IsOlder(previous);
            if (previous != PluginInfo.Version) Save();
        }

        private static bool IsOlder(string? previous) =>
            previous == null || !Version.TryParse(previous, out Version version) || version < new Version(PluginInfo.Version);

        private static string? ReadPrevious()
        {
            try { return File.Exists(DataFolders.LastVersion) ? File.ReadAllText(DataFolders.LastVersion).Trim() : null; }
            catch (Exception e)
            {
                Log.Exception(e, "Reading the last version run failed");
                return PluginInfo.Version;
            }
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(DataFolders.Root);
                AtomicFile.WriteAllText(DataFolders.LastVersion, PluginInfo.Version);
            }
            catch (Exception e) { Log.Exception(e, "Saving the last version run failed"); }
        }
    }
}
