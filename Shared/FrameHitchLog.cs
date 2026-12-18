// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;

namespace Zetori.Shared
{
    internal static class FrameHitchLog
    {
        private const float HitchSeconds = 0.2f;
        private const float WatchUntilSeconds = 180f;

        internal static void Tick(float deltaTime, string phase)
        {
            float uptime = Time.realtimeSinceStartup;
            if (uptime > WatchUntilSeconds || deltaTime < HitchSeconds) return;
            Log.Info($"Frame hitch: {deltaTime * 1000f:0} ms ending at +{uptime:0.0}s ({phase}).");
        }
    }
}
