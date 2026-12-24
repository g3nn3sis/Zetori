// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal sealed class RenderEnvironment
    {
        internal RenderEnvironment(double? replayDuration, int maximumTextureSize, long? freeBytes, Func<string, bool> exists)
        {
            ReplayDuration = replayDuration;
            MaximumTextureSize = maximumTextureSize;
            FreeBytes = freeBytes;
            Exists = exists;
        }

        internal double? ReplayDuration { get; }
        internal int MaximumTextureSize { get; }
        internal long? FreeBytes { get; }
        internal Func<string, bool> Exists { get; }
        internal IReadOnlyCollection<int> Players { get; set; } = Array.Empty<int>();
        internal IReadOnlyCollection<string> CameraPaths { get; set; } = Array.Empty<string>();
        internal IReadOnlyCollection<string> CameraWebs { get; set; } = Array.Empty<string>();
        internal IReadOnlyCollection<FFmpegEncoder>? Encoders { get; set; } = Array.Empty<FFmpegEncoder>();
    }
}
