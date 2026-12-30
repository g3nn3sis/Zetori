// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppGlide
    {
        private const float Seconds = 0.3f;
        private AppFrame from, to, shown;
        private float age = 1;
        private bool known;

        internal void Forget() => known = false;

        internal AppFrame Step(in AppFrame wanted, float elapsed, bool still)
        {
            if (!known || still) (known, age, from, to) = (true, 1, wanted, wanted);
            else if (!to.Matches(wanted)) (from, to, age) = (shown, wanted, 0);
            age = Math.Min(1, age + elapsed / Seconds);
            return shown = age >= 1 ? to : AppFrame.Between(from, to, Easing.InOutCubic(age));
        }
    }
}
