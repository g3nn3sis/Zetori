// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.GameCamera.Framing
{
    internal readonly struct PictureLayout
    {
        internal PictureLayout(FrameRect frame, float darkening, float barShare, Color barColor)
        {
            Frame = frame;
            Darkening = darkening;
            BarShare = barShare;
            BarColor = barColor;
        }

        internal FrameRect Frame { get; }
        internal float Darkening { get; }
        internal float BarShare { get; }
        internal Color BarColor { get; }
    }
}
