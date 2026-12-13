// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Mic
{
    internal sealed class MicHold
    {
        internal bool Engaged { get; private set; }

        internal bool MutesInput { get; private set; }

        internal void Update(bool playing, bool transmitting, bool userMicOpen)
        {
            Engaged = playing || (Engaged && transmitting);
            MutesInput = Engaged && !userMicOpen;
        }
    }
}
