// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal sealed class ReplayInfo
    {
        internal ReplayFacts Facts { get; set; }
        internal ReplayNotes Notes { get; }

        internal ReplayInfo(ReplayFacts facts, ReplayNotes notes)
        {
            Facts = facts;
            Notes = notes;
        }
    }
}
