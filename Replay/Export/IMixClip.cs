// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Export.Spatial;

namespace Zetori.Replay.Export
{
    internal interface IMixClip
    {
        double Start { get; }
        int SampleRate { get; }
        int Channels { get; }
        int Length { get; }
        float Gain { get; }
        AudioEmitter? Emitter { get; }
        float[] Load();
        void Release();
    }
}
