// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal readonly struct RenderRange : IEquatable<RenderRange>
    {
        internal RenderRange(double start, double end)
        {
            Start = start;
            End = end;
        }

        internal double Start { get; }
        internal double End { get; }
        internal double Length => End - Start;
        internal bool IsForward => Finite(Start) && Finite(End) && End > Start;

        public bool Equals(RenderRange other) => Start.Equals(other.Start) && End.Equals(other.End);

        public override bool Equals(object? obj) => obj is RenderRange other && Equals(other);

        public override int GetHashCode() => (Start, End).GetHashCode();

        public override string ToString() => $"{Start} to {End}";

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
