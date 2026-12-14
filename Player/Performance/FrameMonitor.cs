// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;

namespace Zetori.Player.Performance
{
    internal sealed class FrameMonitor : ObjectComponent
    {
        internal static FrameHistory History { get; } = new FrameHistory();

        private void OnEnable() => History.Reset();

        private void Update() => History.Record(Time.unscaledDeltaTime);
    }
}
