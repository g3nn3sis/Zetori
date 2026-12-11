// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Layout;

namespace Zetori.Hud
{
    internal readonly struct HudFlow : IEquatable<HudFlow>
    {
        private HudFlow(BandFade fade, bool mirrored)
        {
            Fade = fade;
            Mirrored = mirrored;
        }

        internal BandFade Fade { get; }

        internal bool Mirrored { get; }

        internal static HudFlow Centered { get; } = new HudFlow(BandFade.OutBothWays, false);

        internal static HudFlow For(HudPosition position) => position switch
        {
            HudPosition.BottomLeft => new HudFlow(BandFade.TowardRight, false),
            HudPosition.BottomRight => new HudFlow(BandFade.TowardLeft, true),
            HudPosition.TopRight => new HudFlow(BandFade.TowardLeft, true),
            _ => Centered
        };

        public bool Equals(HudFlow other) => Fade == other.Fade && Mirrored == other.Mirrored;

        public override bool Equals(object? obj) => obj is HudFlow other && Equals(other);

        public override int GetHashCode() => ((int)Fade << 1) | (Mirrored ? 1 : 0);

        public static bool operator ==(HudFlow left, HudFlow right) => left.Equals(right);

        public static bool operator !=(HudFlow left, HudFlow right) => !left.Equals(right);
    }
}
