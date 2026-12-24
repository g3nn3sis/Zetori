// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Geometry
{
    internal readonly struct FloatQuaternion : IEquatable<FloatQuaternion>
    {
        private const float MinimumLength = 1e-6f;
        private const float NearlyParallel = 0.9995f;
        private const float GimbalThreshold = 0.999999f;
        private const double DegreesPerRadian = 180.0 / Math.PI;

        internal FloatQuaternion(float x, float y, float z, float w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }

        internal float X { get; }
        internal float Y { get; }
        internal float Z { get; }
        internal float W { get; }

        internal static FloatQuaternion Identity => new FloatQuaternion(0f, 0f, 0f, 1f);

        internal FloatQuaternion Normalized
        {
            get
            {
                float length = (float)Math.Sqrt(X * X + Y * Y + Z * Z + W * W);
                if (length < MinimumLength || float.IsNaN(length) || float.IsInfinity(length)) return Identity;
                return new FloatQuaternion(X / length, Y / length, Z / length, W / length);
            }
        }

        internal FloatQuaternion Negated => new FloatQuaternion(-X, -Y, -Z, -W);

        internal FloatQuaternion Inverse => new FloatQuaternion(-X, -Y, -Z, W);

        internal Float3 Forward => Rotate(Float3.Forward);

        internal static float Dot(FloatQuaternion a, FloatQuaternion b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W;

        public static FloatQuaternion operator *(FloatQuaternion a, FloatQuaternion b) => new FloatQuaternion(
            a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y,
            a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
            a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W,
            a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z);

        internal Float3 Rotate(Float3 value)
        {
            var axis = new Float3(X, Y, Z);
            Float3 twice = Float3.Cross(axis, value) * 2f;
            return value + twice * W + Float3.Cross(axis, twice);
        }

        internal static FloatQuaternion Slerp(FloatQuaternion from, FloatQuaternion to, float amount)
        {
            float dot = Dot(from, to);
            if (dot < 0f)
            {
                to = to.Negated;
                dot = -dot;
            }
            float fromWeight = 1f - amount, toWeight = amount;
            if (dot < NearlyParallel)
            {
                double angle = Math.Acos(dot);
                double sine = Math.Sin(angle);
                fromWeight = (float)(Math.Sin((1f - amount) * angle) / sine);
                toWeight = (float)(Math.Sin(amount * angle) / sine);
            }
            return new FloatQuaternion(
                from.X * fromWeight + to.X * toWeight,
                from.Y * fromWeight + to.Y * toWeight,
                from.Z * fromWeight + to.Z * toWeight,
                from.W * fromWeight + to.W * toWeight).Normalized;
        }

        internal static float AngleBetween(FloatQuaternion a, FloatQuaternion b) =>
            (float)(2.0 * Math.Acos(Math.Min(1f, Math.Abs(Dot(a, b)))) * DegreesPerRadian);

        internal static FloatQuaternion FromEuler(float pitch, float yaw, float roll) =>
            AroundAxis(0f, 1f, 0f, yaw) * AroundAxis(1f, 0f, 0f, pitch) * AroundAxis(0f, 0f, 1f, roll);

        internal Float3 ToEuler()
        {
            float sinePitch = -2f * (Y * Z - X * W);
            if (Math.Abs(sinePitch) > GimbalThreshold)
            {
                float lockedYaw = Degrees(Math.Atan2(-2f * (X * Z - Y * W), 1f - 2f * (Y * Y + Z * Z)));
                return new Float3(Math.Sign(sinePitch) * 90f, lockedYaw, 0f);
            }
            return new Float3(
                Degrees(Math.Asin(sinePitch)),
                Degrees(Math.Atan2(2f * (X * Z + Y * W), 1f - 2f * (X * X + Y * Y))),
                Degrees(Math.Atan2(2f * (X * Y + Z * W), 1f - 2f * (X * X + Z * Z))));
        }

        internal static FloatQuaternion LookRotation(Float3 forward, Float3 up)
        {
            Float3 f = forward.Normalized;
            if (f.Equals(Float3.Zero)) return Identity;
            Float3 r = Float3.Cross(up, f).Normalized;
            if (r.Equals(Float3.Zero)) r = Float3.Cross(Math.Abs(f.Y) < 0.5f ? Float3.Up : Float3.Forward, f).Normalized;
            return FromBasis(r, Float3.Cross(f, r), f);
        }

        private static FloatQuaternion FromBasis(Float3 right, Float3 up, Float3 forward)
        {
            float trace = right.X + up.Y + forward.Z;
            if (trace > 0f)
            {
                float s = (float)Math.Sqrt(trace + 1f) * 2f;
                return new FloatQuaternion((up.Z - forward.Y) / s, (forward.X - right.Z) / s, (right.Y - up.X) / s, s * 0.25f).Normalized;
            }
            if (right.X > up.Y && right.X > forward.Z)
            {
                float s = (float)Math.Sqrt(1f + right.X - up.Y - forward.Z) * 2f;
                return new FloatQuaternion(s * 0.25f, (up.X + right.Y) / s, (forward.X + right.Z) / s, (up.Z - forward.Y) / s).Normalized;
            }
            if (up.Y > forward.Z)
            {
                float s = (float)Math.Sqrt(1f + up.Y - right.X - forward.Z) * 2f;
                return new FloatQuaternion((up.X + right.Y) / s, s * 0.25f, (forward.Y + up.Z) / s, (forward.X - right.Z) / s).Normalized;
            }
            float last = (float)Math.Sqrt(1f + forward.Z - right.X - up.Y) * 2f;
            return new FloatQuaternion((forward.X + right.Z) / last, (forward.Y + up.Z) / last, last * 0.25f, (right.Y - up.X) / last).Normalized;
        }

        private static FloatQuaternion AroundAxis(float x, float y, float z, float degrees)
        {
            double half = degrees / DegreesPerRadian * 0.5;
            float sine = (float)Math.Sin(half);
            return new FloatQuaternion(x * sine, y * sine, z * sine, (float)Math.Cos(half));
        }

        private static float Degrees(double radians) => (float)(radians * DegreesPerRadian);

        public bool Equals(FloatQuaternion other) => X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z) && W.Equals(other.W);

        public override bool Equals(object? obj) => obj is FloatQuaternion other && Equals(other);

        public override int GetHashCode() => (X, Y, Z, W).GetHashCode();

        public override string ToString() => $"({X}, {Y}, {Z}, {W})";
    }
}
