// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Text;

namespace Zetori.AutoRef.Speech
{
    internal static class VoiceListScript
    {
        private const char FieldSeparator = '\t';
        private const char LineSeparator = '\n';

        internal static string Build(string listPath)
        {
            var script = new StringBuilder();
            script.AppendLine("$ErrorActionPreference = 'Stop'");
            script.AppendLine("$ProgressPreference = 'SilentlyContinue'");
            script.AppendLine("$null = [Windows.Media.SpeechSynthesis.SpeechSynthesizer, Windows.Media.SpeechSynthesis, ContentType = WindowsRuntime]");
            script.AppendLine("$lines = [string[]]@([Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices | ForEach-Object { $_.DisplayName + [char]9 + $_.Language })");
            script.AppendLine($"[System.IO.File]::WriteAllLines({SpeechScript.Quote(listPath)}, $lines, (New-Object System.Text.UTF8Encoding($false)))");
            return script.ToString();
        }

        internal static IReadOnlyList<InstalledVoice> Parse(string listing)
        {
            var voices = new List<InstalledVoice>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (string line in listing.Split(LineSeparator))
            {
                int separator = line.IndexOf(FieldSeparator);
                if (separator < 0) continue;
                string name = line.Substring(0, separator);
                if (string.IsNullOrWhiteSpace(name) || !names.Add(name)) continue;
                voices.Add(new InstalledVoice(name, line.Substring(separator + 1).Trim()));
            }
            return voices;
        }
    }
}
