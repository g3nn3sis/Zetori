// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Onboarding
{
    internal readonly struct HintState
    {
        public bool Seen { get; }
        public bool Ready { get; }
        public float HoldSeconds { get; }
        public bool Immediate { get; }

        public HintState(bool seen, bool ready, float holdSeconds, bool immediate)
        {
            Seen = seen;
            Ready = ready;
            HoldSeconds = holdSeconds;
            Immediate = immediate;
        }
    }
}
