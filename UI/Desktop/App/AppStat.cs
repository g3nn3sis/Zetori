// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppStat
    {
        private const float Rate = 9f;

        internal string Value { get; private set; } = string.Empty;

        internal string Name { get; private set; } = string.Empty;

        internal float? Share { get; set; }

        internal float Level { get; private set; }

        internal void Set(string value, string name, float? share = null) => (Value, Name, Share) = (value, name, share);

        internal void Step(float elapsed, bool still)
        {
            float wanted = Mathf.Clamp01(Share ?? 0);
            Level = still ? wanted : Easing.Approach(Level, wanted, Rate, elapsed);
        }
    }
}
