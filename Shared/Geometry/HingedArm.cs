// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Geometry
{
    internal readonly struct HingedArm
    {
        private const float LeastLength = 0.0001f;
        private const float LeastSlack = 0.001f;

        internal HingedArm(Float3 shoulder, FloatQuaternion upper, Float3 elbow, FloatQuaternion forearm, Float3 wrist)
        {
            Shoulder = shoulder;
            Upper = upper;
            Elbow = elbow;
            Forearm = forearm;
            Wrist = wrist;
        }

        internal Float3 Shoulder { get; }

        internal FloatQuaternion Upper { get; }

        internal Float3 Elbow { get; }

        internal FloatQuaternion Forearm { get; }

        internal Float3 Wrist { get; }

        internal HingedArm Reach(Float3 target, Float3 elbowSide)
        {
            float upperLength = Float3.Distance(Shoulder, Elbow);
            float forearmLength = Float3.Distance(Elbow, Wrist);
            Float3 hinge = Float3.Cross(Elbow - Shoulder, Wrist - Elbow).Normalized;
            Float3 toTarget = target - Shoulder;
            Float3 aim = toTarget.Normalized;
            Float3 side = (elbowSide - aim * Float3.Dot(elbowSide, aim)).Normalized;
            if (upperLength < LeastLength || forearmLength < LeastLength || hinge.Equals(Float3.Zero) || aim.Equals(Float3.Zero) || side.Equals(Float3.Zero)) return this;
            float distance = Clamp(toTarget.Length, Math.Abs(upperLength - forearmLength) + LeastSlack, upperLength + forearmLength - LeastSlack);
            float along = (upperLength * upperLength - forearmLength * forearmLength + distance * distance) / (2f * distance);
            float across = (float)Math.Sqrt(Math.Max(0f, upperLength * upperLength - along * along));
            Float3 elbow = Shoulder + aim * along + side * across;
            Float3 wrist = Shoulder + aim * distance;
            Float3 bend = Float3.Cross(elbow - Shoulder, wrist - elbow).Normalized;
            return new HingedArm(Shoulder, Turn(Upper, Elbow - Shoulder, hinge, elbow - Shoulder, bend), elbow, Turn(Forearm, Wrist - Elbow, hinge, wrist - elbow, bend), wrist);
        }

        internal static HingedArm Blend(HingedArm from, HingedArm to, float shoulderAmount, float elbowAmount)
        {
            Float3 upperBone = from.Upper.Inverse.Rotate(from.Elbow - from.Shoulder);
            Float3 forearmBone = from.Forearm.Inverse.Rotate(from.Wrist - from.Elbow);
            FloatQuaternion upper = FloatQuaternion.Slerp(from.Upper, to.Upper, shoulderAmount).Normalized;
            FloatQuaternion forearm = (upper * FloatQuaternion.Slerp(from.Upper.Inverse * from.Forearm, to.Upper.Inverse * to.Forearm, elbowAmount)).Normalized;
            Float3 elbow = from.Shoulder + upper.Rotate(upperBone);
            return new HingedArm(from.Shoulder, upper, elbow, forearm, elbow + forearm.Rotate(forearmBone));
        }

        internal static FloatQuaternion Turn(FloatQuaternion rotation, Float3 bone, Float3 axis, Float3 wantedBone, Float3 wantedAxis) =>
            (FloatQuaternion.LookRotation(wantedBone, wantedAxis) * FloatQuaternion.LookRotation(bone, axis).Inverse * rotation).Normalized;

        private static float Clamp(float value, float least, float most) => Math.Max(least, Math.Min(most, value));
    }
}
