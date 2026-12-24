// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.CameraPaths
{
    internal enum PathInterpolation
    {
        Smooth,
        Linear,
        CatmullRom,
        Bezier,
        Hold,
        Cut
    }
}
