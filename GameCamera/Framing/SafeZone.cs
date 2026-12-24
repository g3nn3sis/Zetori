// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.GameCamera.Framing
{
    internal readonly struct SafeZone
    {
        internal const float MaximumInset = 0.45f;

        internal SafeZone(float top, float bottom, float left, float right)
        {
            Top = Bounded(top);
            Bottom = Bounded(bottom);
            Left = Bounded(left);
            Right = Bounded(right);
        }

        internal float Top { get; }
        internal float Bottom { get; }
        internal float Left { get; }
        internal float Right { get; }

        internal static SafeZone For(SafeZonePreset preset, SafeZone custom) => preset switch
        {
            SafeZonePreset.TikTok => new SafeZone(0.07f, 0.19f, 0.06f, 0.11f),
            SafeZonePreset.Shorts => new SafeZone(0.10f, 0.20f, 0.04f, 0.11f),
            SafeZonePreset.Reels => new SafeZone(0.11f, 0.22f, 0.04f, 0.09f),
            SafeZonePreset.Custom => custom,
            _ => default
        };

        internal FrameRect Within(FrameRect frame) => new FrameRect(
            frame.X + frame.Width * Left,
            frame.Y + frame.Height * Bottom,
            frame.Width * (1f - Left - Right),
            frame.Height * (1f - Top - Bottom));

        private static float Bounded(float inset) => float.IsNaN(inset) ? 0f : Math.Max(0f, Math.Min(MaximumInset, inset));
    }
}
