// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base.Remote
{
    internal static class SessionFiles
    {
        private static string Root => Path.Combine(Path.GetTempPath(), PluginInfo.Name);

        internal static string Folder(string name)
        {
            string folder = Path.Combine(Root, name);
            Directory.CreateDirectory(folder);
            return folder;
        }

        internal static string Write(string folderName, string fileName, byte[] bytes)
        {
            string path = Path.Combine(Folder(folderName), fileName);
            File.WriteAllBytes(path, bytes);
            return path;
        }

        internal static void Clear()
        {
            try
            {
                if (Directory.Exists(Root)) Directory.Delete(Root, true);
            }
            catch (Exception e) { Log.Info($"Some session files in {Root} are still in use and stay until the next launch: {e.Message}"); }
        }
    }
}
