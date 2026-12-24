// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export.Spatial
{
    internal sealed class AudioEmitter
    {
        internal AudioEmitter(MotionTrack path, AudioFalloff falloff)
        {
            Path = path;
            Falloff = falloff;
        }

        internal MotionTrack Path { get; }
        internal AudioFalloff Falloff { get; }
    }
}
