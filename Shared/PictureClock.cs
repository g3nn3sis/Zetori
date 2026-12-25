// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Shared
{
    internal static class PictureClock
    {
        internal static bool Paced => Time.captureDeltaTime > 0f;

        internal static float Step => Paced ? Time.deltaTime : Time.unscaledDeltaTime;
    }
}
