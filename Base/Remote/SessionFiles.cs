// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base.Remote
{
    internal static class SessionFiles
    {
        private static readonly string Root = Path.Combine(Path.GetTempPath(), PluginInfo.Name);
        private static readonly string Session = Path.Combine(Root, Guid.NewGuid().ToString("N"));

        internal static string Folder(string name)
        {
            string folder = Path.Combine(Session, name);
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
                if (!Directory.Exists(Root)) return;
                foreach (string folder in Directory.GetDirectories(Root)) Delete(folder, () => Directory.Delete(folder, true));
                foreach (string file in Directory.GetFiles(Root)) Delete(file, () => File.Delete(file));
            }
            catch (Exception e) { Log.Warning($"Clearing session files in {Root} failed: {e.Message}"); }
        }

        private static void Delete(string path, Action delete)
        {
            try { delete(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Log.Debug($"Session files in {path} are still in use and stay until the next launch: {e.Message}");
            }
        }
    }
}
