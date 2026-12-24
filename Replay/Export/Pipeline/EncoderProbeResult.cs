// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class EncoderProbeResult
    {
        internal EncoderProbeResult(string? executable, string version, IReadOnlyList<FFmpegEncoder> encoders)
        {
            Executable = executable;
            Version = version;
            Encoders = encoders;
        }

        internal string? Executable { get; }
        internal string Version { get; }
        internal IReadOnlyList<FFmpegEncoder> Encoders { get; }
    }
}
