// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.GameCamera.Vr
{
    internal static class VrCameraScreenPower
    {
        private const float MinimumWidth = 0.08f;
        private const float MinimumHeight = 0.012f;
        private const float WidthEnd = 0.4f;
        private const float HeightStart = 0.25f;

        internal static float Width(float power) =>
            Easing.Lerp(MinimumWidth, 1f, Easing.OutCubic(power / WidthEnd));

        internal static float Height(float power) =>
            Easing.Lerp(MinimumHeight, 1f, Easing.OutCubic((power - HeightStart) / (1f - HeightStart)));
    }
}
