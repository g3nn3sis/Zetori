// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using System.Text;
using Zetori.Base;

namespace Zetori.AutoRef.Speech
{
    internal sealed class SpeechRenderer
    {
        private const int RenderTimeoutMs = 15000;
        private const string RenderLogKey = "autoref-speech";
        private const string CleanupLogKey = "autoref-speech-cleanup";

        private static readonly string WorkFolder = Path.Combine(Path.GetTempPath(), "Zetori", "AutoRef");
        private static readonly string PowerShellPath = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");

        internal Task<RenderedLine?> Render(string text, int rate) => Task.Run(() => RenderNow(text, rate));

        private static RenderedLine? RenderNow(string text, int rate)
        {
            string name = Guid.NewGuid().ToString("N");
            string textPath = Path.Combine(WorkFolder, name + ".txt");
            string wavPath = Path.Combine(WorkFolder, name + ".wav");
            try
            {
                Directory.CreateDirectory(WorkFolder);
                File.WriteAllText(textPath, text, new UTF8Encoding(false));
                RunPowerShell(SpeechScript.Build(textPath, wavPath, rate));
                return Decode(File.ReadAllBytes(wavPath));
            }
            catch (Exception e)
            {
                Log.ExceptionOnce(RenderLogKey, e, "Rendering an AutoRef call with the Windows voice failed");
                return null;
            }
            finally
            {
                DeleteTempFile(textPath);
                DeleteTempFile(wavPath);
            }
        }

        private static void RunPowerShell(string script)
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
            if (!process.WaitForExit(RenderTimeoutMs))
            {
                Kill(process);
                throw new TimeoutException($"powershell.exe did not finish within {RenderTimeoutMs} ms.");
            }
            process.WaitForExit();
            output.Wait();
            if (process.ExitCode != 0) throw new InvalidOperationException($"powershell.exe exited with code {process.ExitCode}: {error.Result.Trim()}");
        }

        private static RenderedLine Decode(byte[] wav)
        {
            if (!WavPcm.TryDecode(wav, out float[] samples, out int sampleRate, out int channels)) throw new InvalidDataException("The Windows voice did not produce a 16-bit PCM WAV.");
            if (samples.Length < channels) throw new InvalidDataException("The Windows voice produced no audio.");
            VoiceLoudness.Boost(samples);
            return new RenderedLine(samples, sampleRate, channels);
        }

        private static void Kill(Process process)
        {
            try { process.Kill(); }
            catch (Exception e) { Log.ExceptionOnce(CleanupLogKey, e, "Stopping a stuck AutoRef voice process failed"); }
        }

        private static void DeleteTempFile(string path)
        {
            try { File.Delete(path); }
            catch (Exception e) { Log.ExceptionOnce(CleanupLogKey, e, "Deleting an AutoRef voice temp file failed"); }
        }
    }
}
