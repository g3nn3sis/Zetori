// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal interface IMixClip
    {
        double Start { get; }
        int SampleRate { get; }
        int Channels { get; }
        int Length { get; }
        float Gain { get; }
        float[] Load();
        void Release();
    }
}
