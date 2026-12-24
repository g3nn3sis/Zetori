// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Geometry
{
    internal readonly struct Float3 : IEquatable<Float3>
    {
        private const float MinimumLength = 1e-6f;

        internal Float3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        internal float X { get; }
        internal float Y { get; }
        internal float Z { get; }

        internal static Float3 Zero => default;
        internal static Float3 Up => new Float3(0f, 1f, 0f);
        internal static Float3 Forward => new Float3(0f, 0f, 1f);

        internal float LengthSquared => X * X + Y * Y + Z * Z;
        internal float Length => (float)Math.Sqrt(LengthSquared);

        internal Float3 Normalized
        {
            get
            {
                float length = Length;
                return length < MinimumLength ? Zero : this * (1f / length);
            }
        }

        internal bool IsFinite => Finite(X) && Finite(Y) && Finite(Z);

        public static Float3 operator +(Float3 a, Float3 b) => new Float3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        public static Float3 operator -(Float3 a, Float3 b) => new Float3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        public static Float3 operator -(Float3 value) => new Float3(-value.X, -value.Y, -value.Z);

        public static Float3 operator *(Float3 value, float scale) => new Float3(value.X * scale, value.Y * scale, value.Z * scale);

        internal static float Dot(Float3 a, Float3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        internal static Float3 Cross(Float3 a, Float3 b) =>
            new Float3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        internal static float Distance(Float3 a, Float3 b) => (a - b).Length;

        internal static Float3 Lerp(Float3 from, Float3 to, float amount) => from + (to - from) * amount;

        public bool Equals(Float3 other) => X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z);

        public override bool Equals(object? obj) => obj is Float3 other && Equals(other);

        public override int GetHashCode() => (X, Y, Z).GetHashCode();

        public override string ToString() => $"({X}, {Y}, {Z})";

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
