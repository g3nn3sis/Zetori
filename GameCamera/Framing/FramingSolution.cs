// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.GameCamera.Framing
{
    internal readonly struct FramingSolution
    {
        internal FramingSolution(FrameLens output, FrameLens window, FrameRect frame)
        {
            Output = output;
            Window = window;
            Frame = frame;
        }

        internal FrameLens Output { get; }
        internal FrameLens Window { get; }
        internal FrameRect Frame { get; }
    }
}
