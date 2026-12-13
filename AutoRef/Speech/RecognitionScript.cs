// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;

namespace Zetori.AutoRef.Speech
{
    internal static class RecognitionScript
    {
        internal const int NoRecognizerExitCode = 3;
        private const int ConsecutiveSilenceLimit = 25;

        internal static string Build(string wavPath, string textPath)
        {
            var script = new StringBuilder();
            script.AppendLine("$ErrorActionPreference = 'Stop'");
            script.AppendLine("$ProgressPreference = 'SilentlyContinue'");
            script.AppendLine("Add-Type -AssemblyName System.Speech");
            script.AppendLine("$installed = [System.Speech.Recognition.SpeechRecognitionEngine]::InstalledRecognizers() | Where-Object { $_.Culture.Name -like 'en*' } | Sort-Object { $_.Culture.Name -ne 'en-US' } | Select-Object -First 1");
            script.AppendLine($"if (-not $installed) {{ exit {NoRecognizerExitCode} }}");
            script.AppendLine("$recognizer = New-Object System.Speech.Recognition.SpeechRecognitionEngine($installed)");
            script.AppendLine("try");
            script.AppendLine("{");
            script.AppendLine("    $recognizer.LoadGrammar((New-Object System.Speech.Recognition.DictationGrammar))");
            script.AppendLine($"    $recognizer.SetInputToWaveFile({SpeechScript.Quote(wavPath)})");
            script.AppendLine("    $heard = New-Object System.Collections.Generic.List[string]");
            script.AppendLine("    $silences = 0");
            script.AppendLine($"    while ($silences -lt {ConsecutiveSilenceLimit})");
            script.AppendLine("    {");
            script.AppendLine("        try { $result = $recognizer.Recognize() }");
            script.AppendLine("        catch [System.InvalidOperationException] { break }");
            script.AppendLine("        if ($result) { $heard.Add($result.Text); $silences = 0 }");
            script.AppendLine("        else { $silences++ }");
            script.AppendLine("    }");
            script.AppendLine($"    [System.IO.File]::WriteAllText({SpeechScript.Quote(textPath)}, ($heard -join ' '), (New-Object System.Text.UTF8Encoding($false)))");
            script.AppendLine("}");
            script.AppendLine("finally");
            script.AppendLine("{");
            script.AppendLine("    $recognizer.Dispose()");
            script.AppendLine("}");
            return script.ToString();
        }
    }
}
