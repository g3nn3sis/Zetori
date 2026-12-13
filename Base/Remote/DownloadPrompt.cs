// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI;

namespace Zetori.Base.Remote
{
    internal static class DownloadPrompt
    {
        private const float ShowDelay = 1f;
        private const float BytesPerMegabyte = 1024f * 1024f;
        private const float FailureSeconds = 6f;
        private const string Title = "Downloading Assets";
        private const string FailureTitle = "Download Failed";

        private static PromptPanel? panel;
        private static float waited;
        private static float failureShown;
        private static bool showingFailure;

        internal static void Tick(float dt)
        {
            if (RemoteAssets.Settled)
            {
                TickFailure(dt);
                return;
            }
            waited += dt;
            if (waited < ShowDelay) return;
            panel ??= new PromptPanel(Title);
            panel.Tick(dt);
        }

        internal static void Draw() => panel?.Draw(DrawContent);

        private static void TickFailure(float dt)
        {
            string[] failedNames = RemoteAssets.FailedNames;
            failureShown += dt;
            if (failedNames.Length == 0 || failureShown >= FailureSeconds)
            {
                Close();
                return;
            }
            if (!showingFailure || panel == null)
            {
                panel?.Dispose();
                panel = new PromptPanel(FailureTitle);
                showingFailure = true;
            }
            panel.Tick(dt);
        }

        private static void DrawContent(IPanelSurface surface)
        {
            if (RemoteAssets.Settled)
            {
                DrawFailure(surface);
                return;
            }
            surface.Label($"{PluginInfo.Name} is downloading its icons, fonts, models and Discord support. It starts as soon as they finish.");
            surface.ProgressBar(RemoteAssets.Progress);
            surface.Label($"{Megabytes(RemoteAssets.ReceivedBytes)} of {Megabytes(RemoteAssets.TotalBytes)} MB");
        }

        private static void DrawFailure(IPanelSurface surface)
        {
            surface.Label($"{PluginInfo.Name} could not download these assets and starts without them:");
            foreach (string name in RemoteAssets.FailedNames) surface.Label(name);
        }

        private static string Megabytes(long bytes) => (bytes / BytesPerMegabyte).ToString("F1");

        private static void Close()
        {
            if (panel == null) return;
            panel.Dispose();
            panel = null;
        }
    }
}
