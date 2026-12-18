// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using GorillaNetworking;
using UnityEngine.XR;
using Zetori.Base;
using Zetori.GameCamera.Vr;
using Zetori.Updates;
using static Zetori.UI.Loading.LoadingStep;

namespace Zetori.UI.Loading
{
    internal static class LoadingSteps
    {
        internal const int Count = 6;
        private const int PlayerIndex = 0;
        private const int ControlsIndex = 1;
        private const int PlayerChecks = 4;
        private static string? featuresRunning;

        internal static bool GameReady(LoadingStep[] steps) => steps[PlayerIndex].Settled && steps[ControlsIndex].Settled;

        internal static void Read(LoadingStep[] steps, bool gameReady)
        {
            bool failed = PlayFabAuthenticator.instance != null && PlayFabAuthenticator.instance.loginFailed;
            steps[PlayerIndex] = PlayerRig();
            steps[ControlsIndex] = Controls();
            steps[2] = Features(gameReady);
            steps[3] = Cosmetics(failed);
            steps[4] = Network(failed);
            steps[5] = Updates();
        }

        private static LoadingStep PlayerRig()
        {
            const string name = "Local player";
            if (!GorillaTagger.hasInstance || GorillaTagger.Instance == null) return Waiting(name, "Waiting for player");
            if (GorillaTagger.Instance.offlineVRRig == null) return Waiting(name, "Waiting for rig", 1f / PlayerChecks);
            GTPlayer? player = GTPlayer.Instance;
            if (player == null || player.headCollider == null) return Waiting(name, "Waiting for head", 2f / PlayerChecks);
            if (player.mainCamera == null || GorillaTagger.Instance.mainCamera == null) return Waiting(name, "Waiting for view", 3f / PlayerChecks);
            return Done(name, "Rig and view ready");
        }

        private static LoadingStep Controls()
        {
            const string name = "Controls";
            if (!VrCameraRig.HeadsetActive) return Done(name, "Desktop mode");
            if (ControllerInputPoller.instance == null) return Waiting(name, "Waiting for VR input");
            InputDevice headset = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!headset.isValid) return Waiting(name, "Finding headset", 1f / 3f);
            if (!headset.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked)) return Done(name, "VR input available");
            return tracked ? Done(name, "Headset tracked") : Waiting(name, "Waiting for tracking", 2f / 3f);
        }

        private static LoadingStep Features(bool gameReady)
        {
            const string name = "Zetori";
            if (ComponentHost.IsRunning)
            {
                HeadsetPreparation preparation = HeadsetPreparation.Current;
                if (!preparation.Complete(VrCameraRig.HeadsetActive)) return Waiting(name, preparation.State, 0.5f + preparation.Progress * 0.5f);
                return Done(name, featuresRunning ??= $"{ComponentHost.FeatureCount} features running");
            }
            if (ComponentHost.Failed) return Unavailable(name, "Start failed");
            return gameReady ? Waiting(name, "Starting features", 0.5f) : Waiting(name, "Waiting for the game");
        }

        private static LoadingStep Cosmetics(bool signInFailed)
        {
            const string name = "Cosmetics";
            if (CosmeticsV2Spawner_Dirty.isPrepared && CosmeticsController.hasInstance && CosmeticsController.instance != null &&
                CosmeticsController.instance.v2_isCosmeticPlayFabCatalogDataLoaded) return Done(name, "Catalog loaded", false);
            if (signInFailed) return Unavailable(name, "Sign-in failed", false);
            return Waiting(name, !CosmeticsV2Spawner_Dirty.isPrepared ? "Waiting for spawner" : "Waiting for catalog", 0f, false);
        }

        private static LoadingStep Network(bool signInFailed)
        {
            const string name = "Network";
            if (signInFailed) return Unavailable(name, "Sign-in failed", false);
            if (NetworkSystem.Instance == null) return Waiting(name, "Waiting for network", 0f, false);
            return NetworkSystem.Instance.netState switch
            {
                NetSystemState.Initialization => Waiting(name, "Initializing", 0f, false),
                NetSystemState.PingRecon => Waiting(name, "Pinging regions", 0f, false),
                NetSystemState.Connecting => Waiting(name, "Connecting", 0f, false),
                NetSystemState.Disconnecting => Waiting(name, "Disconnecting", 0f, false),
                NetSystemState.Idle => Done(name, "Idle", false),
                NetSystemState.InGame => Done(name, "In game", false),
                _ => Waiting(name, "Unknown state", 0f, false)
            };
        }

        private static LoadingStep Updates()
        {
            const string name = "Plugin updates";
            if (!UpdateCheck.Settled) return Waiting(name, "Checking release", 0f, false);
            if (UpdateCheck.Pending) return Done(name, "In background", false);
            if (UpdateCheck.Failed) return Unavailable(name, "Check failed", false);
            return Done(name, UpdateCheck.Offered != null ? "Update available" : "Check complete", false);
        }
    }
}
