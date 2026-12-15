// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop
{
    internal static class PreviewOrbit
    {
        private const float TurnPerWidth = 180f;
        private const float TiltPerHeight = 90f;
        private const float MaximumTilt = 35f;

        public static Vector2 Drag(Vector2 orbit, float across, float up) =>
            new Vector2(Mathf.Repeat(orbit.x + across * TurnPerWidth, 360f), Mathf.Clamp(orbit.y + up * TiltPerHeight, -MaximumTilt, MaximumTilt));
    }
}
