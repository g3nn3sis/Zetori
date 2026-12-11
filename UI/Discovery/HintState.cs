// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Discovery
{
    internal readonly struct HintState
    {
        internal bool Seen { get; }
        internal bool Ready { get; }
        internal float HoldSeconds { get; }
        internal bool Immediate { get; }

        internal HintState(bool seen, bool ready, float holdSeconds, bool immediate)
        {
            Seen = seen;
            Ready = ready;
            HoldSeconds = holdSeconds;
            Immediate = immediate;
        }
    }
}
