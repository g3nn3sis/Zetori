// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Zetori.Base;

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class EncoderProcess : IDisposable
    {
        private const int MessageLines = 20;

        private static readonly object starting = new object();
        private readonly object gate = new object();
        private readonly Queue<string> messages = new Queue<string>();
        private readonly Process process;
        private readonly Action<string>? lineRead;
        private int framesEncoded;
        private double speed;

        internal EncoderProcess(string executable, string arguments, Action<string>? lineRead = null)
        {
            this.lineRead = lineRead;
            process = new Process
            {
                StartInfo = new ProcessStartInfo(executable, arguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };
            process.OutputDataReceived += (_, line) => Read(line.Data);
            process.ErrorDataReceived += (_, line) => Read(line.Data);
            StartWithUnmarkedInput(process);
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }

        internal Stream Input => process.StandardInput.BaseStream;
        internal bool HasExited => process.HasExited;
        internal int ExitCode => process.ExitCode;

        internal int FramesEncoded
        {
            get { lock (gate) return framesEncoded; }
        }

        internal double Speed
        {
            get { lock (gate) return speed; }
        }

        internal string Messages
        {
            get { lock (gate) return string.Join("\n", messages); }
        }

        internal static (int ExitCode, string Output) Run(string executable, string arguments, TimeSpan timeout, CancellationToken cancellation = default)
        {
            var output = new StringBuilder();
            using var process = new EncoderProcess(executable, arguments, line => { lock (output) output.AppendLine(line); });
            using CancellationTokenRegistration registration = cancellation.Register(process.Kill);
            if (!process.WaitForExit(timeout)) throw new TimeoutException($"'{Path.GetFileName(executable)}' did not finish in time.");
            cancellation.ThrowIfCancellationRequested();
            lock (output) return (process.ExitCode, output.ToString());
        }

        internal void CloseInput() => process.StandardInput.Close();

        internal bool WaitForExit(TimeSpan timeout)
        {
            if (!process.WaitForExit((int)timeout.TotalMilliseconds)) return false;
            process.WaitForExit();
            return true;
        }

        internal void Kill()
        {
            try
            {
                if (!process.HasExited) process.Kill();
            }
            catch (Exception e) when (e is InvalidOperationException or Win32Exception && process.HasExited)
            {
                Log.ExceptionOnce("render-encoder-stop", e, "The encoder had already stopped");
            }
        }

        public void Dispose()
        {
            Kill();
            process.Dispose();
        }

        private static void StartWithUnmarkedInput(Process process)
        {
            lock (starting)
            {
                Encoding previous = Console.InputEncoding;
                bool replaced = previous.GetPreamble().Length > 0 && TryUseInputEncoding(new UTF8Encoding(false));
                try { process.Start(); }
                finally
                {
                    if (replaced) TryUseInputEncoding(previous);
                }
            }
        }

        private static bool TryUseInputEncoding(Encoding encoding)
        {
            try
            {
                Console.InputEncoding = encoding;
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                Log.ExceptionOnce("render-encoder-input", e, "Preparing the encoder's input failed");
                return false;
            }
        }

        private void Read(string? line)
        {
            if (line == null) return;
            lineRead?.Invoke(line);
            lock (gate)
            {
                if (FFmpegProbe.TryParseProgress(line, out FFmpegProgress progress))
                {
                    framesEncoded = progress.Frame ?? framesEncoded;
                    speed = progress.Speed ?? speed;
                    return;
                }
                messages.Enqueue(line);
                if (messages.Count > MessageLines) messages.Dequeue();
            }
        }
    }
}
