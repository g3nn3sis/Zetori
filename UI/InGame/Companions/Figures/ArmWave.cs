// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Rig;
using Zetori.Shared.Geometry;

namespace Zetori.UI.InGame.Companions.Figures
{
    internal sealed class ArmWave : IRigGesture
    {
        private const int Upper = 0;
        private const int Forearm = 1;
        private const int Hand = 2;
        private const int FirstFinger = 3;
        private const int Thumb = FirstFinger;
        private const int IndexFinger = FirstFinger + 2;
        private const int MiddleFinger = FirstFinger + 5;
        private const float ReachShare = 0.6f;
        private const float ArmSway = 13f;
        private const float HandSway = 24f;
        private const float HandLean = 8f;
        private const float RestCurl = 0.1f;
        private const float CurlSway = 0.08f;

        private static readonly Float3 RaisedHand = new Float3(0.74f, 0.6f, 0.3f).Normalized;
        private static readonly Float3 ElbowSide = new Float3(1f, -1.25f, -0.15f);
        private static readonly Float3 HeadSide = new Float3(-1f, 0f, 0f);

        private readonly FigureWave wave;
        private readonly Transform[] bones;
        private readonly RigFinger[] fingers;

        private ArmWave(FigureWave wave, Transform[] bones, RigFinger[] fingers)
        {
            this.wave = wave;
            this.bones = bones;
            this.fingers = fingers;
        }

        public IReadOnlyList<Transform> Bones => bones;

        public bool Active => wave.Waving;

        internal static ArmWave? Create(VRRig rig, FigureWave wave)
        {
            if (!rig.TryGetComponent(out GorillaIK arms)) return null;
            RigFinger[] fingers = RigFinger.RightHand(rig);
            var bones = new List<Transform> { arms.rightUpperArm, arms.rightLowerArm, arms.rightHand };
            foreach (RigFinger finger in fingers) bones.Add(finger.Bone);
            return bones.Contains(null!) ? null : new ArmWave(wave, bones.ToArray(), fingers);
        }

        public void Shape(Pose[] live, Pose[] posed)
        {
            var resting = new HingedArm(live[Upper].position.ToFloat3(), live[Upper].rotation.ToFloatQuaternion(), live[Forearm].position.ToFloat3(), live[Forearm].rotation.ToFloatQuaternion(), live[Hand].position.ToFloat3());
            float reach = (Float3.Distance(resting.Shoulder, resting.Elbow) + Float3.Distance(resting.Elbow, resting.Wrist)) * ReachShare;
            Float3 aim = FloatQuaternion.FromEuler(0f, 0f, -ArmSway * wave.ArmSwing).Rotate(RaisedHand);
            HingedArm raised = resting.Reach(resting.Shoulder + aim * reach, ElbowSide);
            HingedArm arm = HingedArm.Blend(resting, raised, wave.ShoulderWeight, wave.ElbowWeight);
            posed[Upper] = new Pose(arm.Shoulder.ToVector3(), arm.Upper.ToQuaternion());
            posed[Forearm] = new Pose(arm.Elbow.ToVector3(), arm.Forearm.ToQuaternion());
            posed[Hand] = new Pose(arm.Wrist.ToVector3(), HandRotation(live));
            for (int i = 0; i < fingers.Length; i++) ShapeFinger(i, live, posed);
        }

        private Quaternion HandRotation(Pose[] live)
        {
            Vector3 wrist = live[Hand].position;
            Float3 fingerSide = ((live[IndexFinger].position + live[MiddleFinger].position) * 0.5f - wrist).ToFloat3();
            Float3 thumbSide = (live[Thumb].position - wrist).ToFloat3();
            FloatQuaternion sway = FloatQuaternion.FromEuler(HandLean, 0f, -HandSway * wave.HandSwing);
            FloatQuaternion open = HingedArm.Turn(live[Hand].rotation.ToFloatQuaternion(), fingerSide, thumbSide, sway.Rotate(Float3.Up), sway.Rotate(HeadSide));
            return Quaternion.Slerp(live[Hand].rotation, open.ToQuaternion(), wave.HandWeight);
        }

        private void ShapeFinger(int finger, Pose[] live, Pose[] posed)
        {
            int bone = FirstFinger + finger;
            int parent = bone is Thumb or IndexFinger or MiddleFinger ? Hand : bone - 1;
            Quaternion carried = posed[parent].rotation * Quaternion.Inverse(live[parent].rotation);
            RigFinger joint = fingers[finger];
            Quaternion now = joint.Bone.localRotation;
            Quaternion waved = Quaternion.Slerp(joint.Open, joint.Closed, RestCurl + CurlSway * wave.FingerSwing);
            Quaternion opened = Quaternion.Inverse(now) * Quaternion.Slerp(now, waved, wave.HandWeight);
            posed[bone] = new Pose(posed[parent].position + carried * (live[bone].position - live[parent].position), carried * live[bone].rotation * opened);
        }
    }
}
