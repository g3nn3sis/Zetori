// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;

namespace Zetori.AutoRef.Rules.Rounds
{
    internal sealed class Countdown
    {
        private float? startedAt;
        private int lastCalled;

        public bool Started => startedAt.HasValue;

        public float Remaining(float from, float now)
        {
            startedAt ??= now;
            return from - (now - startedAt.Value);
        }

        public bool TryCall(float remaining, int from, out int number)
        {
            number = (int)Math.Ceiling(remaining);
            if (number > from || number == lastCalled)
                return false;

            lastCalled = number;
            return true;
        }

        public void Stop()
        {
            startedAt = null;
            lastCalled = 0;
        }
    }
}
