// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using Zetori.Base;

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class RenderSink : IDisposable
    {
        private const int FramesInFlight = 4;
        private const int BytesPerPixel = 4;

        private static readonly TimeSpan ExitPatience = TimeSpan.FromSeconds(5);

        private readonly FramePump pump;
        private readonly EncoderProcess? encoder;
        private readonly string target;
        private readonly string temporary;
        private readonly bool overwrite;
        private readonly (string Executable, string Arguments, string Output)? soundtrack;
        private EncoderProcess? muxer;
        private bool committed;

        private RenderSink(RenderJob job, string target, string temporary, EncoderProcess? encoder, FramePump pump,
            (string Executable, string Arguments, string Output)? soundtrack = null)
        {
            this.soundtrack = soundtrack;
            overwrite = job.OverwriteConfirmed;
            this.target = target;
            this.temporary = temporary;
            this.encoder = encoder;
            this.pump = pump;
            Output = target;
        }

        internal string Output { get; private set; }

        internal int Written => pump.Written;

        internal static RenderSink Video(RenderJob job, FFmpegEncoder codec, string executable, string target, string? audio)
        {
            string temporary = OutputPath.TemporaryVideo(target);
            File.Delete(temporary);
            (string, string, string)? soundtrack = null;
            if (audio != null)
            {
                string muxed = OutputPath.TemporaryMux(target);
                soundtrack = (executable, FFmpegArguments.Mux(job, temporary, audio, muxed), muxed);
            }
            var process = new EncoderProcess(executable, FFmpegArguments.Encode(job, codec, temporary));
            var pump = new FramePump((frame, _) => process.Input.Write(frame, 0, frame.Length), FrameBytes(job), FramesInFlight, process.CloseInput);
            return new RenderSink(job, target, temporary, process, pump, soundtrack);
        }

        internal static RenderSink Sequence(RenderJob job, string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (string frame in Directory.GetFiles(folder, "frame_*.png")) File.Delete(frame);
            uint width = (uint)job.Width, height = (uint)job.Height;
            var pump = new FramePump(
                (frame, index) => File.WriteAllBytes(
                    OutputPath.FrameFile(folder, index), ImageConversion.EncodeArrayToPNG(frame, GraphicsFormat.R8G8B8A8_SRGB, width, height)),
                FrameBytes(job), FramesInFlight);
            return new RenderSink(job, folder, folder, null, pump);
        }

        internal bool TryRent(out byte[] buffer)
        {
            ThrowIfBroken();
            return pump.TryRent(out buffer);
        }

        internal void Submit(byte[] buffer) => pump.Submit(buffer);

        internal void Return(byte[] buffer) => pump.Return(buffer);

        internal void Finish() => pump.Finish();

        internal bool TryComplete()
        {
            ThrowIfBroken();
            if (!pump.Drained) return false;
            if (encoder != null)
            {
                if (!Succeeded(encoder)) return false;
                string finished = temporary;
                if (soundtrack is { } mux)
                {
                    if (!Succeeded(muxer ??= StartMux(mux.Executable, mux.Arguments))) return false;
                    finished = mux.Output;
                }
                Output = OutputPath.Publish(finished, target, overwrite);
            }
            committed = true;
            return true;
        }

        public void Dispose()
        {
            pump.Abort();
            encoder?.Kill();
            encoder?.WaitForExit(ExitPatience);
            muxer?.Kill();
            muxer?.WaitForExit(ExitPatience);
            pump.Dispose();
            encoder?.Dispose();
            muxer?.Dispose();
            try
            {
                if (encoder != null)
                {
                    File.Delete(temporary);
                    if (soundtrack is { } mux) File.Delete(mux.Output);
                }
                else if (!committed)
                    for (int i = 0; i <= pump.Written; i++) File.Delete(OutputPath.FrameFile(temporary, i));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Log.Exception(e, "Removing the unfinished render failed");
            }
        }

        private static EncoderProcess StartMux(string executable, string arguments)
        {
            var process = new EncoderProcess(executable, arguments);
            process.CloseInput();
            return process;
        }

        private static bool Succeeded(EncoderProcess process)
        {
            if (!process.HasExited || !process.WaitForExit(ExitPatience)) return false;
            if (process.ExitCode != 0) throw new IOException($"The encoder failed. {process.Messages}");
            return true;
        }

        private void ThrowIfBroken()
        {
            if (pump.Failure is not { } failure) return;
            string said = encoder?.Messages ?? string.Empty;
            throw new IOException(said.Length > 0 ? $"The encoder stopped. {said}" : failure.Message, failure);
        }

        private static int FrameBytes(RenderJob job) => checked(job.Width * job.Height * BytesPerPixel);
    }
}
