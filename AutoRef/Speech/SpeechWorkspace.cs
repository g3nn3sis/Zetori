// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using System.Text;
using Zetori.Base;

namespace Zetori.AutoRef.Speech
{
    internal static class SpeechWorkspace
    {
        private const string CleanupLogKey = "autoref-speech-cleanup";

        private static readonly string WorkFolder = Path.Combine(Path.GetTempPath(), "Zetori", "AutoRef");
        private static readonly string PowerShellPath = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");

        internal static string PathFor(string fileName) => Path.Combine(WorkFolder, fileName);

        internal static void Prepare() => Directory.CreateDirectory(WorkFolder);

        internal static int Run(string script, int timeoutMs, int? toleratedExitCode = null)
        {
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            var startInfo = new ProcessStartInfo(PowerShellPath, "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand " + encoded)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("powershell.exe did not start.");
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> error = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(timeoutMs))
            {
                Kill(process);
                throw new TimeoutException($"powershell.exe did not finish within {timeoutMs} ms.");
            }
            process.WaitForExit();
            output.Wait();
            if (process.ExitCode != 0 && process.ExitCode != toleratedExitCode) throw new InvalidOperationException($"powershell.exe exited with code {process.ExitCode}: {error.Result.Trim()}");
            return process.ExitCode;
        }

        internal static void Delete(string path)
        {
            try { File.Delete(path); }
            catch (Exception e) { Log.ExceptionOnce(CleanupLogKey, e, "Deleting an AutoRef voice temp file failed"); }
        }

        private static void Kill(Process process)
        {
            try { process.Kill(); }
            catch (Exception e) { Log.ExceptionOnce(CleanupLogKey, e, "Stopping a stuck AutoRef voice process failed"); }
        }
    }
}
