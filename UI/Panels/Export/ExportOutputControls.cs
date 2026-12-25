// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Replay.Export;
using Zetori.Replay.Export.Pipeline;
using Zetori.Shared;

namespace Zetori.UI.Panels.Export
{
    internal static class ExportOutputControls
    {
        internal const string EncoderNotice = "MP4 rendering downloads FFmpeg (114 MiB) if needed and runs it locally.";

        private const int PathLength = 240;
        private const int NameLength = 120;

        private static readonly Action OpenOutput = () => FolderOpener.Open(RenderService.OutputFolder);
        private static readonly Action CheckEncoders = RenderService.FindEncoders;

        internal static void Draw(IPanelSurface panel, ExportProposal? current)
        {
            if (panel.Fold("Output")) panel.Indented(() => DrawOutput(panel, current));
        }

        private static void DrawOutput(IPanelSurface panel, ExportProposal? current)
        {
            ExportPaths paths = RenderService.Paths;
            ExportDraft draft = RenderService.Draft;

            panel.Label("File Name");
            draft.FileName = panel.TextField(draft.FileName, NameLength);
            panel.Hint("Leave empty to name the video after the replay.");
            if (current?.Target is { Length: > 0 } target) panel.Label($"Saves as {Path.GetFileName(target)}");

            panel.Label("Output Folder");
            string folder = panel.TextField(paths.Output, PathLength);
            panel.Hint("Full folder path. Leave empty to use your Videos folder.");
            if (folder != paths.Output)
            {
                paths.Output = folder;
                RenderService.SavePaths();
            }
            panel.Label(RenderService.OutputFolder);
            panel.Button("Open Folder", OpenOutput);
            panel.Hint("Show the folder videos are saved to.");
            if (!CasterConfig.AdvancedMode.Value) return;

            panel.Label("Custom FFmpeg (optional)");
            string executable = panel.TextField(paths.Encoder, PathLength);
            panel.Hint("Leave blank for automatic setup, or enter the full path to your own ffmpeg.exe.");
            if (executable != paths.Encoder)
            {
                paths.Encoder = executable;
                RenderService.SavePaths();
            }
            panel.Label(EncoderStatus());
            panel.Button("Check FFmpeg", CheckEncoders, !RenderService.Probing && !RenderService.Running);
            panel.Hint("Test available encoders without downloading anything.");
        }

        private static string EncoderStatus()
        {
            if (RenderService.Probing) return "Checking FFmpeg...";
            EncoderProbeResult? found = RenderService.Encoders;
            if (found?.Executable == null) return "FFmpeg is set up automatically when you render.";
            if (found.Encoders.Count == 0) return "No working encoder found. Render will try automatic setup.";
            return $"FFmpeg {found.Version}: {string.Join(", ", found.Encoders.Select(encoder => encoder.DisplayName))}";
        }
    }
}
