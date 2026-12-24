// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Storage;

namespace Zetori.Replay.Library
{
    internal static class ReplayScanner
    {
        internal static List<ReplayScanRow> Scan(string folder)
        {
            var rows = new List<ReplayScanRow>();
            var directory = new DirectoryInfo(folder);
            if (!directory.Exists) return rows;
            Dictionary<string, FileInfo> files = directory.GetFiles().ToDictionary(file => file.Name, StringComparer.OrdinalIgnoreCase);
            foreach (FileInfo file in files.Values)
                if (file.Name.EndsWith(ReplayFiles.ReplayExtension, StringComparison.OrdinalIgnoreCase)) rows.Add(Describe(file, files));
            rows.Sort((first, second) => second.Date.CompareTo(first.Date));
            return rows;
        }

        internal static long Bytes(string folder)
        {
            var directory = new DirectoryInfo(folder);
            return directory.Exists ? directory.GetFiles().Sum(file => file.Length) : 0L;
        }

        private static ReplayScanRow Describe(FileInfo replay, IReadOnlyDictionary<string, FileInfo> files)
        {
            string name = replay.Name.Substring(0, replay.Name.Length - ReplayFiles.ReplayExtension.Length);
            long size = replay.Length;
            foreach (string extension in ReplayFiles.Companions)
                if (files.TryGetValue(name + extension, out FileInfo companion)) size += companion.Length;
            bool hasCameraPath = files.ContainsKey(name + ReplayFiles.CameraPathsExtension) || files.ContainsKey(name + ReplayFiles.CameraPathExtension);
            return new ReplayScanRow(name, replay.Length, replay.LastWriteTimeUtc.Ticks, replay.LastWriteTime, hasCameraPath, size);
        }
    }
}
