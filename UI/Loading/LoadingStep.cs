// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Loading
{
    internal readonly struct LoadingStep
    {
        internal LoadingStep(string name, string state, float fraction) : this(name, state, fraction, fraction >= 1f)
        {
        }

        internal LoadingStep(string name, string state, float fraction, bool settled)
        {
            Name = name;
            State = state;
            Fraction = fraction;
            Settled = settled;
        }

        internal string Name { get; }

        internal string State { get; }

        internal float Fraction { get; }

        internal bool Settled { get; }
    }
}
