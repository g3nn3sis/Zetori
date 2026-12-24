// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;

namespace Zetori.Replay.Export
{
    internal sealed class ExportPaths
    {
        private const string EncoderKey = "FFmpeg = ";
        private const string OutputKey = "Output = ";

        internal string Encoder { get; set; } = string.Empty;
        internal string Output { get; set; } = string.Empty;

        internal string OutputOr(string fallback) => Output.Length > 0 ? Output : fallback;

        internal static ExportPaths Load(string path)
        {
            var paths = new ExportPaths();
            if (!File.Exists(path)) return paths;
            foreach (string line in File.ReadAllLines(path))
            {
                if (line.StartsWith(EncoderKey, StringComparison.Ordinal)) paths.Encoder = line.Substring(EncoderKey.Length).Trim();
                else if (line.StartsWith(OutputKey, StringComparison.Ordinal)) paths.Output = line.Substring(OutputKey.Length).Trim();
            }
            return paths;
        }

        internal void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            AtomicFile.WriteAllLines(path, new[] { EncoderKey + Encoder, OutputKey + Output });
        }
    }
}
