// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using System.Text;

namespace Zetori.AutoRef.Speech
{
    internal static class SpeechScript
    {
        internal const int MinimumRate = -10;
        internal const int MaximumRate = 10;
        private const int OutputSampleRate = 24000;

        internal static string Build(string textPath, string wavPath, int rate)
        {
            int clampedRate = Math.Max(MinimumRate, Math.Min(MaximumRate, rate));
            var script = new StringBuilder();
            script.AppendLine("$ErrorActionPreference = 'Stop'");
            script.AppendLine("$ProgressPreference = 'SilentlyContinue'");
            script.AppendLine("Add-Type -AssemblyName System.Speech");
            script.AppendLine($"$text = Get-Content -LiteralPath {Quote(textPath)} -Raw -Encoding UTF8");
            script.AppendLine("$synthesizer = New-Object System.Speech.Synthesis.SpeechSynthesizer");
            script.AppendLine("try");
            script.AppendLine("{");
            script.AppendLine($"    $synthesizer.Rate = {clampedRate.ToString(CultureInfo.InvariantCulture)}");
            script.AppendLine($"    $format = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo({OutputSampleRate.ToString(CultureInfo.InvariantCulture)}, [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)");
            script.AppendLine($"    $synthesizer.SetOutputToWaveFile({Quote(wavPath)}, $format)");
            script.AppendLine("    $synthesizer.Speak($text)");
            script.AppendLine("    $synthesizer.SetOutputToNull()");
            script.AppendLine("}");
            script.AppendLine("finally");
            script.AppendLine("{");
            script.AppendLine("    $synthesizer.Dispose()");
            script.AppendLine("}");
            return script.ToString();
        }

        private static string Quote(string value) => "'" + value.Replace("'", "''") + "'";
    }
}
