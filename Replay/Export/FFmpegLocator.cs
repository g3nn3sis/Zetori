// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal static class FFmpegLocator
    {
        internal const string ExecutableName = "ffmpeg.exe";
        internal const string DataFolderName = "Encoder";

        internal static string? Locate(string? configuredPath, string dataRoot, string? searchPath, Func<string, bool> fileExists) =>
            Candidates(configuredPath, dataRoot, searchPath).FirstOrDefault(fileExists);

        private static IEnumerable<string> Candidates(string? configuredPath, string dataRoot, string? searchPath)
        {
            string configured = Clean(configuredPath);
            if (IsRooted(configured)) yield return configured;
            if (IsRooted(dataRoot)) yield return Path.Combine(dataRoot, DataFolderName, ExecutableName);
            foreach (string entry in (searchPath ?? string.Empty).Split(Path.PathSeparator))
            {
                string folder = Clean(entry);
                if (IsRooted(folder)) yield return Path.Combine(folder, ExecutableName);
            }
        }

        private static string Clean(string? path) => (path ?? string.Empty).Trim().Trim('"').Trim();

        private static bool IsRooted(string path) =>
            path.Length > 0 && path.IndexOfAny(Path.GetInvalidPathChars()) < 0 && Path.IsPathRooted(path);
    }
}
