// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.ComponentModel;
using System.Net;
using Zetori.Base;

namespace Zetori.Replay.Export.Pipeline
{
    internal static class EncoderProbe
    {
        private const string SearchPathVariable = "PATH";

        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(15);

        internal static Task<EncoderProbeResult> Start(string configuredPath, RenderJob? job = null, CancellationToken cancellation = default, Action<int>? progress = null)
        {
            string root = DataFolders.Root;
            return Task.Run(() =>
            {
                string? local = FFmpegLocator.Locate(configuredPath, root, Environment.GetEnvironmentVariable(SearchPathVariable), File.Exists);
                return Resolve(job, local, path => Probe(path, cancellation), install => FFmpegPackage.Resolve(install, cancellation, progress));
            }, cancellation);
        }

        internal static EncoderProbeResult Resolve(RenderJob? job, string? local, Func<string, EncoderProbeResult> probe, Func<bool, string?> package)
        {
            if (local != null)
            {
                EncoderProbeResult found = probe(local);
                if (job == null || EncoderSelection.Choose(job, found.Encoders).IsAvailable) return found;
            }
            string? cached;
            try { cached = package(job != null); }
            catch (Exception e) when (e is WebException or IOException or InvalidDataException or UnauthorizedAccessException)
            {
                throw new IOException($"Could not prepare FFmpeg. Check your connection and free space, then retry. {e.Message}", e);
            }
            return cached == null ? new EncoderProbeResult(null, string.Empty, Array.Empty<FFmpegEncoder>()) : probe(cached);
        }

        private static EncoderProbeResult Probe(string executable, CancellationToken cancellation)
        {
            var usable = new List<FFmpegEncoder>();
            string version = FFmpegProbe.ParseVersion(Output(executable, FFmpegArguments.Version, cancellation) ?? string.Empty) ?? string.Empty;
            foreach (FFmpegEncoder encoder in FFmpegProbe.ParseEncoders(Output(executable, FFmpegArguments.Encoders, cancellation) ?? string.Empty))
                if (Output(executable, FFmpegArguments.TestEncode(encoder), cancellation) != null)
                    usable.Add(encoder);
            return new EncoderProbeResult(executable, version, usable);
        }

        private static string? Output(string executable, string arguments, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            try
            {
                (int exitCode, string output) = EncoderProcess.Run(executable, arguments, Patience, cancellation);
                return exitCode == 0 ? output : null;
            }
            catch (Exception e) when (e is Win32Exception or TimeoutException or InvalidOperationException or IOException)
            {
                Log.Warning($"'{Path.GetFileName(executable)}' could not be run: {e.Message}");
                return null;
            }
        }
    }
}
