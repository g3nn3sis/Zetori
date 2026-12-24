// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.ComponentModel;
using Zetori.Base;

namespace Zetori.Replay.Export.Pipeline
{
    internal static class EncoderProbe
    {
        private const string SearchPathVariable = "PATH";

        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(15);

        internal static Task<EncoderProbeResult> Start(string configuredPath)
        {
            string root = DataFolders.Root;
            return Task.Run(() => Probe(configuredPath, root));
        }

        private static EncoderProbeResult Probe(string configuredPath, string root)
        {
            string? executable = FFmpegLocator.Locate(configuredPath, root, Environment.GetEnvironmentVariable(SearchPathVariable), File.Exists);
            var usable = new List<FFmpegEncoder>();
            if (executable == null) return new EncoderProbeResult(null, string.Empty, usable);
            string version = FFmpegProbe.ParseVersion(Output(executable, FFmpegArguments.Version) ?? string.Empty) ?? string.Empty;
            foreach (FFmpegEncoder encoder in FFmpegProbe.ParseEncoders(Output(executable, FFmpegArguments.Encoders) ?? string.Empty))
                if (Output(executable, FFmpegArguments.TestEncode(encoder)) != null)
                    usable.Add(encoder);
            return new EncoderProbeResult(executable, version, usable);
        }

        private static string? Output(string executable, string arguments)
        {
            try
            {
                (int exitCode, string output) = EncoderProcess.Run(executable, arguments, Patience);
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
