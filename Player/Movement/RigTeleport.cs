// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections;
using Zetori.Base;
using Zetori.GameCamera;
using Zetori.GameCamera.Modes;
using Zetori.Replay;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.XR;

namespace Zetori.Player.Movement
{
    internal sealed class RigTeleport : ObjectComponent
    {
        private const int MaxAttempts = 10;
        private const float LandingTolerance = 0.25f;

        private static readonly Vector3 TableHead = new Vector3(-64.4189f, 2.679f, -63.378f);
        private static readonly Quaternion TableFacing = Quaternion.Euler(0f, 47.9719f, 0.0003f);

        private static RigTeleport? instance;

        private Coroutine? settling;
        private GTPlayer? ignoringSurfaces;
        private LayerMask savedLocomotionLayers;

        internal static bool Allowed => instance != null && !ReplaySession.IsReplaying;

        protected override void Awake()
        {
            base.Awake();
            instance = this;
        }

        internal static void HeadTo(Vector3 position, Quaternion facing)
        {
            if (Allowed) instance!.Begin(position, facing);
        }

        internal static void ToTable() => HeadTo(TableHead, TableFacing);

        internal static void ToStump()
        {
            if (LaunchSpawn.Captured) HeadTo(LaunchSpawn.Head, LaunchSpawn.Facing);
        }

        internal static VRRig? SpectatedPlayer =>
            CameraManager.RunsSpectator && NetworkedPlayerManager.IsOtherPlayer(NetworkedPlayerManager.SelectedPlayer)
                ? NetworkedPlayerManager.SelectedPlayer
                : null;

        internal static void ToPlayer(VRRig player) => ToEyes(HeadView.Eyes(player));

        internal static void ToView()
        {
            VRRig? player = SpectatedPlayer;
            if (player != null) ToPlayer(player);
            else if (CameraManager.camera is { IsAlive: true } camera) ToEyes(new Pose(camera.Transform.position, camera.Transform.rotation));
        }

        private static void ToEyes(Pose eyes) => HeadTo(eyes.position, Quaternion.Euler(eyes.rotation.eulerAngles.x, eyes.rotation.eulerAngles.y, 0f));

        private void Begin(Vector3 head, Quaternion facing)
        {
            if (settling != null) StopCoroutine(settling);
            settling = StartCoroutine(Settle(head, facing));
        }

        private IEnumerator Settle(Vector3 head, Quaternion facing)
        {
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                yield return null;
                GTPlayer? player = GTPlayer.Instance;
                GorillaTagger? tagger = GorillaTagger.Instance;
                if (!Allowed || player == null || tagger == null || !Ready(player, tagger)) break;
                if (attempt > 0 && Landed(player, head)) break;
                IgnoreSurfaces(player);
                if (!TryTeleport(player, tagger, head, facing)) break;
            }
            RestoreSurfaces();
            settling = null;
        }

        private void IgnoreSurfaces(GTPlayer player)
        {
            if (ignoringSurfaces == player) return;
            RestoreSurfaces();
            savedLocomotionLayers = player.locomotionEnabledLayers;
            player.locomotionEnabledLayers = 0;
            ignoringSurfaces = player;
        }

        private void RestoreSurfaces()
        {
            if (ignoringSurfaces != null) ignoringSurfaces.locomotionEnabledLayers = savedLocomotionLayers;
            ignoringSurfaces = null;
        }

        private static bool Ready(GTPlayer player, GorillaTagger tagger) =>
            player.mainCamera != null && tagger.offlineVRRig != null && tagger.headCollider != null;

        private static bool Landed(GTPlayer player, Vector3 head) =>
            (player.mainCamera.transform.position - head).sqrMagnitude <= LandingTolerance * LandingTolerance;

        private static bool TryTeleport(GTPlayer player, GorillaTagger tagger, Vector3 head, Quaternion facing)
        {
            try
            {
                Face(player, tagger, facing);
                player.TeleportTo(head, player.transform.rotation, false, true);
                TagHold.Local.Teleported(Time.unscaledTime);
                return true;
            }
            catch (Exception e)
            {
                Log.Exception(e, "Teleporting the player failed");
                return false;
            }
        }

        private static void Face(GTPlayer player, GorillaTagger tagger, Quaternion facing)
        {
            if (XRSettings.isDeviceActive) player.Turn(Mathf.DeltaAngle(player.mainCamera.transform.eulerAngles.y, facing.eulerAngles.y));
            else tagger.headCollider.transform.rotation = facing;
        }

        protected override void OnDestroy()
        {
            RestoreSurfaces();
            if (instance == this) instance = null;
            base.OnDestroy();
        }
    }
}
