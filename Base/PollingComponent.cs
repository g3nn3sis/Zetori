// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Base
{
    internal abstract class PollingComponent : ObjectComponent
    {
        private float nextPoll;

        protected abstract float IntervalSeconds { get; }

        protected abstract string FailureMessage { get; }

        protected abstract void Poll();

        internal void Update() => Tick(Time.unscaledTime);

        internal void Tick(float now)
        {
            if (now < nextPoll) return;
            nextPoll = now + IntervalSeconds;
            try { Poll(); }
            catch (Exception e) { Log.ExceptionOnce(GetType().Name, e, FailureMessage); }
        }
    }
}
