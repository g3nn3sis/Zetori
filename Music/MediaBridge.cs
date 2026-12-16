// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using System.Text;
using Newtonsoft.Json;
using Zetori.Base;

namespace Zetori.Music
{
    internal sealed class MediaBridge : IDisposable
    {
        private const int RequestTimeoutMs = 9000;

        private readonly object gate = new object();
        private Process? process;
        private bool stopped;

        internal MediaState Read(string command, string app, string? mixer)
        {
            Process worker;
            lock (gate)
            {
                if (stopped) return new MediaState();
                worker = process ??= Start();
            }
            try
            {
                bool volume = command is "Softer" or "Louder";
                worker.StandardInput.WriteLine(volume ? "Read" : command);
                Task<string> line = worker.StandardOutput.ReadLineAsync();
                if (!line.Wait(RequestTimeoutMs)) throw new TimeoutException("Windows media timed out.");
                string json = line.Result ?? throw new EndOfStreamException("Windows media stopped.");
                MediaState state = JsonConvert.DeserializeObject<MediaState>(json) ?? throw new InvalidDataException();
                if (state.Active)
                {
                    int delta = !volume || state.App != app ? 0 : command == "Louder" ? 5 : -5;
                    if (state.App == app) state.Mixer = mixer;
                    state.Volume = MediaVolume.Read(state, delta);
                    if (volume) state.Accepted = delta != 0 && state.Volume >= 0;
                }
                return state;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private static Process Start()
        {
            byte[] bytes = EmbeddedResources.Read("Zetori.Music.MediaSession.ps1") ?? throw new FileNotFoundException("Windows media script missing.");
            string script = Convert.ToBase64String(Encoding.Unicode.GetBytes(Encoding.UTF8.GetString(bytes)));
            string shell = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
            var info = new ProcessStartInfo(shell, "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand " + script)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                StandardOutputEncoding = Encoding.UTF8
            };
            Process worker = Process.Start(info) ?? throw new InvalidOperationException("Windows PowerShell did not start.");
            try
            {
                worker.BeginErrorReadLine();
                return worker;
            }
            catch
            {
                worker.StandardInput.Close();
                worker.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            Process? worker;
            lock (gate)
            {
                stopped = true;
                worker = process;
                process = null;
            }
            if (worker == null) return;
            try
            {
                if (!worker.HasExited) worker.Kill();
            }
            catch (Exception e) { Log.ExceptionOnce("media-stop", e, "Closing Windows media failed"); }
            finally { worker.Dispose(); }
        }
    }
}
