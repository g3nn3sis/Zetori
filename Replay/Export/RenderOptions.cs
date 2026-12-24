// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    [Flags]
    internal enum RenderOptions
    {
        None = 0,
        Hud = 1,
        Nametags = 2,
        Minimap = 4,
        Scoreboard = 8,
        BroadcastGraphics = 16,
        Letterbox = 32,
        Framing = 64,
        Zfx = 128
    }
}
