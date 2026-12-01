// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base.Remote
{
    internal static class LegacyExtracts
    {
        private const string FontPrefix = "Zetori.Fonts.";
        private const string FFmpegFile = "ffmpeg.exe";
        private const string PartialSuffix = ".tmp";

        internal static void Remove()
        {
            foreach (string name in RemoteAssets.Names(FontPrefix))
                Delete(Path.Combine(DataFolders.Fonts, name.Substring(FontPrefix.Length)));
            Delete(Path.Combine(DataFolders.Tools, FFmpegFile));
            Delete(Path.Combine(DataFolders.Tools, FFmpegFile + PartialSuffix));
            try
            {
                if (Directory.Exists(DataFolders.Tools) && !Directory.EnumerateFileSystemEntries(DataFolders.Tools).Any()) Directory.Delete(DataFolders.Tools);
            }
            catch (Exception e) { Log.Exception(e, $"Removing the empty {DataFolders.Tools} folder failed"); }
        }

        private static void Delete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception e) { Log.Exception(e, $"Removing the old extracted {path} failed"); }
        }
    }
}
