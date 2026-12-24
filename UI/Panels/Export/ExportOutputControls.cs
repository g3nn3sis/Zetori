// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Replay.Export;
using Zetori.Replay.Export.Pipeline;
using Zetori.Shared;

namespace Zetori.UI.Panels.Export
{
    internal static class ExportOutputControls
    {
        private const int PathLength = 240;
        private const int NameLength = 120;

        private static readonly Action OpenOutput = () => FolderOpener.Open(RenderService.OutputFolder);
        private static readonly Action CheckEncoders = () => RenderService.FindEncoders(true);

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

            panel.Label("FFmpeg");
            string executable = panel.TextField(paths.Encoder, PathLength);
            panel.Hint("Full path to ffmpeg.exe. Leave empty to search the Encoder folder and your PATH.");
            if (executable != paths.Encoder)
            {
                paths.Encoder = executable;
                RenderService.SavePaths();
            }
            panel.Label(EncoderStatus());
            panel.Button("Check FFmpeg", CheckEncoders, !RenderService.Probing);
            panel.Hint("Look for FFmpeg again and test which encoders work on this computer.");
        }

        private static string EncoderStatus()
        {
            if (RenderService.Probing) return "Checking FFmpeg...";
            EncoderProbeResult? found = RenderService.Encoders;
            if (found == null) return "FFmpeg has not been checked.";
            if (found.Executable == null)
                return "FFmpeg was not found. MP4 needs an FFmpeg build you trust: put ffmpeg.exe in "
                    + $"{Path.Combine(DataFolders.Root, FFmpegLocator.DataFolderName)} or type its path above. PNG sequences work without it.";
            if (found.Encoders.Count == 0) return "This FFmpeg has no video encoder that works here.";
            return $"FFmpeg {found.Version}: {string.Join(", ", found.Encoders.Select(encoder => encoder.DisplayName))}";
        }
    }
}
