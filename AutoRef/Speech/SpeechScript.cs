// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using System.Text;
using Zetori.AutoRef.Rules;

namespace Zetori.AutoRef.Speech
{
    internal static class SpeechScript
    {
        internal const int MinimumRate = -10;
        internal const int MaximumRate = 10;
        internal const float MinimumPitch = 0.5f;
        internal const float MaximumPitch = 1.5f;
        private const float NormalPitch = 1f;
        private const float PitchTolerance = 0.001f;
        private const double FastestFactor = 3d;
        private const double SlowestSpeakingRate = 0.5;
        private const string PowerShellSingleQuotes = "'‘’‚‛";

        internal static string Build(string textPath, string wavPath, VoiceStyle style)
        {
            int clampedRate = Math.Max(MinimumRate, Math.Min(MaximumRate, style.Rate));
            double speakingRate = Math.Max(SlowestSpeakingRate, Math.Pow(FastestFactor, clampedRate / (double)MaximumRate));
            var script = new StringBuilder();
            script.AppendLine("$ErrorActionPreference = 'Stop'");
            script.AppendLine("$ProgressPreference = 'SilentlyContinue'");
            script.AppendLine("Add-Type -AssemblyName System.Runtime.WindowsRuntime");
            script.AppendLine("$null = [Windows.Media.SpeechSynthesis.SpeechSynthesizer, Windows.Media.SpeechSynthesis, ContentType = WindowsRuntime]");
            script.AppendLine($"$text = [string](Get-Content -LiteralPath {Quote(textPath)} -Raw -Encoding UTF8)");
            script.AppendLine("$synthesizer = New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer");
            script.AppendLine("try");
            script.AppendLine("{");
            script.AppendLine("    $male = [Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices | Where-Object { $_.Gender -eq 'Male' -and $_.Language -like 'en*' } | Sort-Object { $_.Language -ne 'en-US' } | Select-Object -First 1");
            script.AppendLine("    if ($male) { $synthesizer.Voice = $male }");
            AppendChosenVoice(script, style.Voice);
            script.AppendLine($"    $synthesizer.Options.SpeakingRate = {speakingRate.ToString("0.###", CultureInfo.InvariantCulture)}");
            AppendPitch(script, style.Pitch);
            script.AppendLine("    $asTask = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } | Select-Object -First 1");
            script.AppendLine("    $task = $asTask.MakeGenericMethod([Windows.Media.SpeechSynthesis.SpeechSynthesisStream]).Invoke($null, @($synthesizer.SynthesizeTextToStreamAsync($text)))");
            script.AppendLine("    $source = [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($task.Result)");
            script.AppendLine($"    $target = [System.IO.File]::Create({Quote(wavPath)})");
            script.AppendLine("    try { $source.CopyTo($target) }");
            script.AppendLine("    finally { $target.Dispose(); $source.Dispose() }");
            script.AppendLine("}");
            script.AppendLine("finally");
            script.AppendLine("{");
            script.AppendLine("    $synthesizer.Dispose()");
            script.AppendLine("}");
            return script.ToString();
        }

        internal static string Quote(string value)
        {
            var quoted = new StringBuilder("'");
            foreach (char character in value)
            {
                if (PowerShellSingleQuotes.IndexOf(character) >= 0) quoted.Append(character);
                quoted.Append(character);
            }
            return quoted.Append('\'').ToString();
        }

        private static void AppendChosenVoice(StringBuilder script, string voice)
        {
            if (voice.Length == 0) return;
            script.AppendLine($"    $chosen = [Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices | Where-Object {{ $_.DisplayName -eq {Quote(voice)} }} | Select-Object -First 1");
            script.AppendLine("    if ($chosen) { $synthesizer.Voice = $chosen }");
        }

        private static void AppendPitch(StringBuilder script, float pitch)
        {
            float clampedPitch = Math.Max(MinimumPitch, Math.Min(MaximumPitch, pitch));
            if (!(Math.Abs(clampedPitch - NormalPitch) > PitchTolerance)) return;
            script.AppendLine($"    try {{ $synthesizer.Options.AudioPitch = {clampedPitch.ToString("0.###", CultureInfo.InvariantCulture)} }} catch {{ }}");
        }
    }
}
