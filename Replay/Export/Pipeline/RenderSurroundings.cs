// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Replay.Playback;

namespace Zetori.Replay.Export.Pipeline
{
    internal static class RenderSurroundings
    {
        internal static RenderEnvironment For(
            RenderJob job, ReplayPlayer replay, IReadOnlyList<FFmpegEncoder>? encoders, bool hasPath, bool hasWeb, Func<string, bool> exists) =>
            new RenderEnvironment(replay.Recording.Duration, SystemInfo.maxTextureSize, FreeBytes(job.OutputDirectory), exists)
            {
                Players = replay.Puppets.Select(puppet => puppet.Actor.Id).ToArray(),
                CameraPaths = hasPath ? new[] { job.Camera.Name } : Array.Empty<string>(),
                CameraWebs = hasWeb ? new[] { job.Camera.Name } : Array.Empty<string>(),
                Encoders = encoders
            };

        private static long? FreeBytes(string directory)
        {
            try
            {
                string? root = Path.GetPathRoot(Path.GetFullPath(directory));
                return root is { Length: > 0 } && !root.StartsWith(@"\\", StringComparison.Ordinal) ? new DriveInfo(root).AvailableFreeSpace : (long?)null;
            }
            catch (Exception e) when (e is IOException or ArgumentException or UnauthorizedAccessException or NotSupportedException)
            {
                return null;
            }
        }
    }
}
