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
        private const string Title = "Downloading Assets";

        private static PromptPanel? panel;
        private static float waited;

        internal static void Tick(float dt)
        {
            if (RemoteAssets.Settled)
            {
                Close();
                return;
            }
            waited += dt;
            if (waited < ShowDelay) return;
            panel ??= new PromptPanel(Title);
            panel.Tick(dt);
        }

        internal static void Draw() => panel?.Draw(DrawContent);

        private static void DrawContent(IPanelSurface surface)
        {
            surface.Label($"{PluginInfo.Name} is downloading its fonts, models and HUD. It starts as soon as they finish.");
            surface.ProgressBar(RemoteAssets.Progress);
            surface.Label($"{Megabytes(RemoteAssets.ReceivedBytes)} of {Megabytes(RemoteAssets.TotalBytes)} MB");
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
