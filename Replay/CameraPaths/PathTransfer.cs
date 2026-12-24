// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Export;
using Zetori.Replay.Storage;

namespace Zetori.Replay.CameraPaths
{
    internal static class PathTransfer
    {
        internal static string Export(PathTrack track, string folder, string replayName)
        {
            Directory.CreateDirectory(folder);
            string stem = OutputPath.Sanitise($"{replayName} - {track.Name}");
            string file = Path.Combine(folder, stem + ReplayFiles.CameraPathsExtension);
            for (int copy = 2; File.Exists(file); copy++) file = Path.Combine(folder, $"{stem} ({copy}){ReplayFiles.CameraPathsExtension}");
            if (!PathSetCodec.Write(file, new PathSet(new[] { track }, 0))) throw new IOException($"'{file}' could not be written.");
            return file;
        }

        internal static PathSet Read(string file)
        {
            string extension = Path.GetExtension(file);
            if (string.Equals(extension, ReplayFiles.CameraPathExtension, StringComparison.OrdinalIgnoreCase))
            {
                var single = new PathSet();
                CameraPathFile.Import(file, single.Active);
                return single;
            }
            if (!string.Equals(extension, ReplayFiles.CameraPathsExtension, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Only camera path files can be imported.");
            if (PathSetCodec.Read(file, out PathSet set) != SidecarState.Loaded)
                throw new InvalidDataException("The file is damaged or comes from a newer Zetori.");
            return set;
        }
    }
}
