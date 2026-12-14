// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaNetworking;
using Zetori.Base.Remote;

namespace Zetori.UI.Loading
{
    internal static class LoadingSteps
    {
        internal const int Count = 4;

        private const float BytesPerMegabyte = 1024f * 1024f;
        private const string FilesName = "Zetori files";
        private const string GorillaName = "Gorilla";
        private const string CosmeticsName = "Cosmetics";
        private const string ServersName = "Servers";

        internal static LoadingStep[] Read() => new[] { Files(), Gorilla(), Cosmetics(), Servers() };

        private static LoadingStep Files()
        {
            string total = Megabytes(RemoteAssets.TotalBytes);
            if (!RemoteAssets.Settled)
                return new LoadingStep(FilesName, $"{Megabytes(RemoteAssets.ReceivedBytes)} / {total} MB", RemoteAssets.Progress, false);
            int failed = RemoteAssets.FailedNames.Length;
            if (failed > 0) return new LoadingStep(FilesName, $"{failed} failed", RemoteAssets.Progress, true);
            return new LoadingStep(FilesName, $"{total} MB", 1f);
        }

        private static LoadingStep Gorilla() => GorillaTagger.hasInstance
            ? new LoadingStep(GorillaName, "Spawned", 1f)
            : new LoadingStep(GorillaName, "Spawning", 0f);

        private static LoadingStep Cosmetics()
        {
            if (!CosmeticsV2Spawner_Dirty.isPrepared) return new LoadingStep(CosmeticsName, "Loading", 0f);
            return CosmeticsController.hasInstance && CosmeticsController.instance.v2_isCosmeticPlayFabCatalogDataLoaded
                ? new LoadingStep(CosmeticsName, "Ready", 1f)
                : new LoadingStep(CosmeticsName, "Fetching catalog", 0.5f);
        }

        private static LoadingStep Servers()
        {
            if (PlayFabAuthenticator.instance != null && PlayFabAuthenticator.instance.loginFailed)
                return new LoadingStep(ServersName, "Sign-in failed", 0f, true);
            if (NetworkSystem.Instance == null) return new LoadingStep(ServersName, "Waiting", 0f);
            return NetworkSystem.Instance.netState switch
            {
                NetSystemState.Initialization => new LoadingStep(ServersName, "Signing in", 0f),
                NetSystemState.PingRecon => new LoadingStep(ServersName, "Pinging", 0.5f),
                NetSystemState.Connecting => new LoadingStep(ServersName, "Joining room", 1f),
                NetSystemState.InGame => new LoadingStep(ServersName, "In a room", 1f),
                _ => new LoadingStep(ServersName, "Connected", 1f)
            };
        }

        private static string Megabytes(long bytes) => (bytes / BytesPerMegabyte).ToString("F1");
    }
}
