// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Remote;

namespace Zetori.UI.Loading
{
    internal static class LoadingScreen
    {
        private const float BytesPerMegabyte = 1024f * 1024f;

        private static readonly LoadingProgress progress = new LoadingProgress();
        private static LoadingCard? card;

        internal static bool Showing => !progress.Finished;

        internal static void Tick(float dt)
        {
            if (Showing && RemoteAssets.Settled) progress.Tick(dt, GameLoad.Fraction);
            if (Showing) card ??= new LoadingCard();
            else Close();
        }

        internal static void Draw()
        {
            if (card == null) return;
            if (RemoteAssets.Settled) card.Draw(GameLoad.Status, progress.Shown, FailureNote());
            else card.Draw(DownloadStatus(), RemoteAssets.Progress, string.Empty);
        }

        private static string DownloadStatus() =>
            $"Downloading assets, {Megabytes(RemoteAssets.ReceivedBytes)} of {Megabytes(RemoteAssets.TotalBytes)} MB";

        private static string FailureNote()
        {
            string[] failed = RemoteAssets.FailedNames;
            if (failed.Length == 0) return string.Empty;
            return $"{PluginInfo.Name} could not download these and starts without them: {string.Join(", ", failed)}";
        }

        private static string Megabytes(long bytes) => (bytes / BytesPerMegabyte).ToString("F1");

        private static void Close()
        {
            card?.Dispose();
            card = null;
        }
    }
}
