// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Generic;

namespace Zetori.AutoRef.Rules
{
    internal interface IRefereeOutput
    {
        void Say(string line);

        void Direct(string line);

        void Call(string line);

        void Cue(string line);

        void Withdraw(string line);

        void SetTagged(IReadOnlyCollection<string> keys);

        void Tag(string key);

        void Freeze(string key);

        void ShowClock(float seconds);

        void SetScore(int a, int b);

        void Mark(RefereeMark mark, int round);
    }
}
