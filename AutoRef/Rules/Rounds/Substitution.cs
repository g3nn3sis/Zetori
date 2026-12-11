// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules.Rounds
{
    internal sealed class Substitution
    {
        public Substitution(Contestant incoming, Contestant outgoing)
        {
            Incoming = incoming;
            Outgoing = outgoing;
        }

        public Contestant Incoming { get; }

        public Contestant Outgoing { get; }
    }
}
