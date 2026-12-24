// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Shared.Geometry
{
    public sealed class HingedArmTests
    {
        private const float Close = 0.0005f;
        private static readonly FloatQuaternion UpperRotation = FloatQuaternion.FromEuler(20f, 40f, -70f);
        private static readonly FloatQuaternion ForearmRotation = FloatQuaternion.FromEuler(-35f, 10f, 15f);
        private static readonly HingedArm Resting = new HingedArm(
            new Float3(0.13f, -0.03f, -0.03f), UpperRotation, new Float3(0.23f, -0.41f, -0.09f), ForearmRotation, new Float3(0.27f, -0.79f, -0.03f));

        private static void AssertNear(Float3 expected, Float3 actual) => Assert.InRange(Float3.Distance(expected, actual), 0f, Close);

        private static Float3 Hinge(HingedArm arm, FloatQuaternion bone) => bone.Inverse.Rotate(Float3.Cross(arm.Elbow - arm.Shoulder, arm.Wrist - arm.Elbow).Normalized);

        [Fact]
        public void ReachesTheTargetWithoutStretching()
        {
            Float3 target = Resting.Shoulder + new Float3(0.35f, 0.42f, 0.12f);
            HingedArm raised = Resting.Reach(target, new Float3(1f, -1f, 0f));
            AssertNear(target, raised.Wrist);
            Assert.Equal(Float3.Distance(Resting.Shoulder, Resting.Elbow), Float3.Distance(raised.Shoulder, raised.Elbow), 3);
            Assert.Equal(Float3.Distance(Resting.Elbow, Resting.Wrist), Float3.Distance(raised.Elbow, raised.Wrist), 3);
        }

        [Fact]
        public void TheElbowOnlyBendsAroundItsOwnHinge()
        {
            HingedArm raised = Resting.Reach(Resting.Shoulder + new Float3(0.3f, 0.45f, 0.1f), new Float3(1f, -1f, 0f));
            AssertNear(Hinge(Resting, Resting.Upper), Hinge(raised, raised.Upper));
            AssertNear(Hinge(Resting, Resting.Forearm), Hinge(raised, raised.Forearm));
        }

        [Fact]
        public void BonesTurnWithTheJointsTheyCarry()
        {
            HingedArm raised = Resting.Reach(Resting.Shoulder + new Float3(0.3f, 0.45f, 0.1f), new Float3(1f, -1f, 0f));
            AssertNear(Resting.Upper.Inverse.Rotate(Resting.Elbow - Resting.Shoulder), raised.Upper.Inverse.Rotate(raised.Elbow - raised.Shoulder));
            AssertNear(Resting.Forearm.Inverse.Rotate(Resting.Wrist - Resting.Elbow), raised.Forearm.Inverse.Rotate(raised.Wrist - raised.Elbow));
        }

        [Theory]
        [InlineData(0.05f)]
        [InlineData(5f)]
        public void TargetsOutOfRangeKeepTheArmWhole(float distance)
        {
            HingedArm raised = Resting.Reach(Resting.Shoulder + new Float3(0f, distance, 0f), new Float3(1f, 0f, 0f));
            Assert.True(raised.Wrist.IsFinite);
            Assert.Equal(Float3.Distance(Resting.Elbow, Resting.Wrist), Float3.Distance(raised.Elbow, raised.Wrist), 3);
        }

        [Fact]
        public void BlendingStaysAttachedFromRestToRaised()
        {
            HingedArm raised = Resting.Reach(Resting.Shoulder + new Float3(0.3f, 0.45f, 0.1f), new Float3(1f, -1f, 0f));
            AssertNear(Resting.Wrist, HingedArm.Blend(Resting, raised, 0f, 0f).Wrist);
            AssertNear(raised.Wrist, HingedArm.Blend(Resting, raised, 1f, 1f).Wrist);
            HingedArm half = HingedArm.Blend(Resting, raised, 0.6f, 0.4f);
            Assert.Equal(Float3.Distance(Resting.Shoulder, Resting.Elbow), Float3.Distance(half.Shoulder, half.Elbow), 3);
            Assert.Equal(Float3.Distance(Resting.Elbow, Resting.Wrist), Float3.Distance(half.Elbow, half.Wrist), 3);
        }
    }
}
