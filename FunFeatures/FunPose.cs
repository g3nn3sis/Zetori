// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Photon.Pun;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.Cheats.Signals;
using Zetori.GameCamera.Vr;
using Zetori.Replay;

namespace Zetori.FunFeatures
{
    internal static class FunPose
    {
        private const float PhaseDegreesPerSecond = 180f;
        private const float FlipDegrees = 180f;
        private const float LieFlatDegrees = -90f;
        private const float ArmReach = 1.5f;
        private const float ArmHeight = -0.15f;
        private const float ZombieHandSpread = 0.2f;

        private static readonly FunEffect[] ArmEffects = { FunEffect.HelicopterArms, FunEffect.TPose, FunEffect.ZombieArms };
        private static readonly FunEffect[] AllEffects = (FunEffect[])Enum.GetValues(typeof(FunEffect));

        private static VRRig? posedRig;
        private static Quaternion uprightBody;
        private static Pose uprightHead;
        private static Pose uprightLeftHand;
        private static Pose uprightRightHand;
        private static float phase;

        internal static bool Available => RoomAllowed && !VrCameraRig.HeadsetActive && !ReplaySession.IsReplaying;

        internal static string Status
        {
            get
            {
                if (VrCameraRig.HeadsetActive) return "Unavailable while a headset is in use.";
                if (ReplaySession.IsReplaying) return "Unavailable in replay.";
                if (!RoomAllowed) return "Only works in private rooms and modded lobbies.";
                return PhotonNetwork.InRoom ? "Everyone in the room can see these." : "Join a private room or modded lobby for others to see these.";
            }
        }

        internal static bool AnyOn => Array.Exists(AllEffects, IsOn);

        private static bool RoomAllowed =>
            !PhotonNetwork.InRoom
            || (NetworkSystem.Instance != null && NetworkSystem.Instance.SessionIsPrivate)
            || CheatSignals.ModdedLobby;

        internal static ConfigEntry<bool> Setting(FunEffect effect) => effect switch
        {
            FunEffect.UpsideDown => CasterConfig.FunUpsideDown,
            FunEffect.LieFlat => CasterConfig.FunLieFlat,
            FunEffect.Spin => CasterConfig.FunSpin,
            FunEffect.Tumble => CasterConfig.FunTumble,
            FunEffect.SpinningHead => CasterConfig.FunSpinningHead,
            FunEffect.UpsideDownHead => CasterConfig.FunUpsideDownHead,
            FunEffect.HelicopterArms => CasterConfig.FunHelicopterArms,
            FunEffect.TPose => CasterConfig.FunTPose,
            FunEffect.ZombieArms => CasterConfig.FunZombieArms,
            _ => throw new ArgumentOutOfRangeException(nameof(effect))
        };

        internal static bool IsOn(FunEffect effect) => Setting(effect).Value;

        internal static void Set(FunEffect effect, bool on)
        {
            if (on && Array.IndexOf(ArmEffects, effect) >= 0) SwitchOff(ArmEffects);
            Setting(effect).Value = on;
        }

        internal static void StopAll() => SwitchOff(AllEffects);

        private static void SwitchOff(FunEffect[] effects)
        {
            foreach (FunEffect effect in effects) Setting(effect).Value = false;
        }

        internal static bool IsPosed(VRRig rig) => posedRig != null && posedRig == rig;

        internal static Quaternion UprightRotation(Transform body) =>
            posedRig != null && posedRig.transform == body ? uprightBody : body.rotation;

        internal static void Restore(VRRig rig)
        {
            if (!IsPosed(rig)) return;
            rig.transform.rotation = uprightBody;
            PutBack(rig.head.rigTarget, uprightHead);
            PutBack(rig.leftHand.rigTarget, uprightLeftHand);
            PutBack(rig.rightHand.rigTarget, uprightRightHand);
            posedRig = null;
        }

        internal static void Apply(VRRig rig)
        {
            if (AnyOn && !RoomAllowed) StopAll();
            if (!AnyOn || !Available) return;
            SaveUpright(rig);
            phase = Mathf.Repeat(phase + PhaseDegreesPerSecond * CasterConfig.FunSpeed.Value * Time.deltaTime, 360f);
            PoseBody(rig);
            PoseHead(rig.head.rigTarget);
            PoseArms(rig);
        }

        private static void SaveUpright(VRRig rig)
        {
            uprightBody = rig.transform.rotation;
            uprightHead = LocalPose(rig.head.rigTarget);
            uprightLeftHand = LocalPose(rig.leftHand.rigTarget);
            uprightRightHand = LocalPose(rig.rightHand.rigTarget);
            posedRig = rig;
        }

        private static Pose LocalPose(Transform part) => new Pose(part.localPosition, part.localRotation);

        private static void PutBack(Transform part, Pose local) => part.SetLocalPositionAndRotation(local.position, local.rotation);

        private static void PoseBody(VRRig rig)
        {
            Transform body = rig.transform;
            Pose head = PoseOn(body, rig.head.rigTarget);
            Pose leftHand = PoseOn(body, rig.leftHand.rigTarget);
            Pose rightHand = PoseOn(body, rig.rightHand.rigTarget);
            body.rotation = uprightBody * BodyTurn();
            Carry(body, rig.head.rigTarget, head);
            Carry(body, rig.leftHand.rigTarget, leftHand);
            Carry(body, rig.rightHand.rigTarget, rightHand);
        }

        private static Quaternion BodyTurn() =>
            Quaternion.Euler(0f, When(FunEffect.Spin, phase), 0f)
            * Quaternion.Euler(When(FunEffect.LieFlat, LieFlatDegrees), 0f, 0f)
            * Quaternion.Euler(0f, 0f, When(FunEffect.UpsideDown, FlipDegrees) + When(FunEffect.Tumble, phase));

        private static Pose PoseOn(Transform body, Transform part) =>
            new Pose(body.InverseTransformPoint(part.position), Quaternion.Inverse(body.rotation) * part.rotation);

        private static void Carry(Transform body, Transform part, Pose onBody) =>
            part.SetPositionAndRotation(body.TransformPoint(onBody.position), body.rotation * onBody.rotation);

        private static void PoseHead(Transform head)
        {
            if (!IsOn(FunEffect.SpinningHead) && !IsOn(FunEffect.UpsideDownHead)) return;
            head.rotation *= Quaternion.Euler(0f, When(FunEffect.SpinningHead, phase), When(FunEffect.UpsideDownHead, FlipDegrees));
        }

        private static void PoseArms(VRRig rig)
        {
            if (IsOn(FunEffect.TPose)) PlaceHands(rig, new Vector3(-ArmReach, ArmHeight, 0f), new Vector3(ArmReach, ArmHeight, 0f));
            else if (IsOn(FunEffect.ZombieArms)) PlaceHands(rig, new Vector3(-ZombieHandSpread, ArmHeight, ArmReach), new Vector3(ZombieHandSpread, ArmHeight, ArmReach));
            else if (IsOn(FunEffect.HelicopterArms)) SpinHands(rig);
        }

        private static void SpinHands(VRRig rig)
        {
            Vector3 sideways = Quaternion.Euler(0f, phase, 0f) * (Vector3.right * ArmReach);
            Vector3 lift = Vector3.up * ArmHeight;
            PlaceHands(rig, lift - sideways, lift + sideways);
        }

        private static void PlaceHands(VRRig rig, Vector3 leftOffset, Vector3 rightOffset)
        {
            rig.leftHand.rigTarget.position = rig.transform.TransformPoint(leftOffset);
            rig.rightHand.rigTarget.position = rig.transform.TransformPoint(rightOffset);
        }

        private static float When(FunEffect effect, float degrees) => IsOn(effect) ? degrees : 0f;
    }
}
