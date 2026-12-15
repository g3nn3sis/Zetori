// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using FluxUI.Loading;
using GorillaLocomotion;
using GorillaNetworking;
using UnityEngine.XR;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Updates;
using static FluxUI.Loading.LoadingStep;

namespace Zetori.UI.Loading
{
    internal static class LoadingSteps
    {
        internal const int Count = 6;

        internal static void Read(LoadingStep[] steps)
        {
            bool failed = PlayFabAuthenticator.instance != null && PlayFabAuthenticator.instance.loginFailed;
            steps[0] = PlayerRig();
            steps[1] = CameraManager.camera is { IsAlive: true }
                ? Done("Spectator camera", "Available")
                : Waiting("Spectator camera", "Looking for camera");
            steps[2] = Controls();
            steps[3] = Cosmetics(failed);
            steps[4] = Network(failed);
            steps[5] = Updates();
        }

        private static LoadingStep PlayerRig()
        {
            const string name = "Local player";
            if (!GorillaTagger.hasInstance || GorillaTagger.Instance == null) return Waiting(name, "Waiting for player");
            if (GorillaTagger.Instance.offlineVRRig == null) return Waiting(name, "Waiting for rig");
            GTPlayer? player = GTPlayer.Instance;
            if (player == null || player.headCollider == null) return Waiting(name, "Waiting for head");
            if (player.mainCamera == null || GorillaTagger.Instance.mainCamera == null) return Waiting(name, "Waiting for view");
            return Done(name, "Rig and view ready");
        }

        private static LoadingStep Controls()
        {
            const string name = "Controls";
            if (!VrCameraRig.HeadsetActive) return Done(name, "Desktop mode");
            if (ControllerInputPoller.instance == null) return Waiting(name, "Waiting for VR input");
            InputDevice headset = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!headset.isValid) return Waiting(name, "Finding headset");
            if (!headset.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked)) return Done(name, "VR input available");
            return tracked ? Done(name, "Headset tracked") : Waiting(name, "Waiting for tracking");
        }

        private static LoadingStep Cosmetics(bool signInFailed)
        {
            const string name = "Cosmetics";
            if (CosmeticsV2Spawner_Dirty.isPrepared && CosmeticsController.hasInstance && CosmeticsController.instance != null &&
                CosmeticsController.instance.v2_isCosmeticPlayFabCatalogDataLoaded) return Done(name, "Catalog loaded");
            if (signInFailed) return Unavailable(name, "Sign-in failed");
            return !CosmeticsV2Spawner_Dirty.isPrepared ? Waiting(name, "Waiting for spawner") : Waiting(name, "Waiting for catalog");
        }

        private static LoadingStep Network(bool signInFailed)
        {
            const string name = "Network";
            if (signInFailed) return Unavailable(name, "Sign-in failed");
            if (NetworkSystem.Instance == null) return Waiting(name, "Waiting for network");
            return NetworkSystem.Instance.netState switch
            {
                NetSystemState.Initialization => Waiting(name, "Initializing"),
                NetSystemState.PingRecon => Waiting(name, "Pinging regions"),
                NetSystemState.Connecting => Waiting(name, "Connecting"),
                NetSystemState.Disconnecting => Waiting(name, "Disconnecting"),
                NetSystemState.Idle => Done(name, "Idle"),
                NetSystemState.InGame => Done(name, "In game"),
                _ => Waiting(name, "Unknown state")
            };
        }

        private static LoadingStep Updates()
        {
            const string name = "Plugin updates";
            if (!UpdateCheck.Settled) return Waiting(name, "Checking release");
            if (UpdateCheck.Pending) return Done(name, "In background");
            if (UpdateCheck.Failed) return Unavailable(name, "Check failed");
            return Done(name, UpdateCheck.Offered != null ? "Update available" : "Check complete");
        }
    }
}
