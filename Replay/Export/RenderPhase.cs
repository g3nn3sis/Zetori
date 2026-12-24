// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal enum RenderPhase
    {
        Preparing,
        WarmingUp,
        Rendering,
        Finishing,
        Completed,
        Failed,
        Cancelled
    }
}
