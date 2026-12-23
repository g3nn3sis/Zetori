// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;

namespace Zetori.World
{
    internal sealed class TimeHold : ObjectComponent
    {
        private void Update()
        {
            try { TimeManager.Maintain(); }
            catch (Exception e) { Log.ExceptionOnce("time-hold", e, "Holding the time of day failed"); }
        }

        protected override void OnDestroy()
        {
            try { TimeManager.LetGo(); }
            catch (Exception e) { Log.Exception(e, "Letting go of the time of day failed"); }
            base.OnDestroy();
        }
    }
}
