// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Meta.Voice.NLayer;
using Zetori.AutoRef.Speech;
using Zetori.Base;

namespace Zetori.Mic.Soundboard
{
    internal static class SoundDecoder
    {
        private const string Mp3 = ".mp3";
        private const string Wav = ".wav";
        private const int FramesPerRead = 8192;
        private const int SecondsDecodedBeforePlaying = 2;

        internal static bool Reads(string path) => Is(path, Mp3) || Is(path, Wav);

        internal static Task<(float[] Mono, int SampleRate)> Start(string path)
        {
            var playable = new TaskCompletionSource<(float[] Mono, int SampleRate)>();
            Task.Run(() =>
            {
                try
                {
                    if (Is(path, Mp3)) ReadMp3(path, playable);
                    else playable.TrySetResult(ReadWav(path));
                }
                catch (Exception e)
                {
                    if (!playable.TrySetException(e)) Log.Exception(e, $"Reading the rest of '{Path.GetFileName(path)}' failed");
                }
            });
            return playable.Task;
        }

        internal static float[] ToMono(float[] samples, int channels)
        {
            var mono = new float[samples.Length / channels];
            MixDown(samples, channels, mono, 0, mono.Length);
            return mono;
        }

        private static void ReadMp3(string path, TaskCompletionSource<(float[] Mono, int SampleRate)> playable)
        {
            using var file = new MpegFile(path);
            int channels = file.Channels;
            int sampleRate = file.SampleRate;
            var mono = new float[Math.Max(0L, file.Length) / (sizeof(float) * channels)];
            var buffer = new float[FramesPerRead * channels];
            int filled = 0;
            int read;
            while (filled < mono.Length && (read = file.ReadSamples(buffer, 0, buffer.Length)) > 0)
            {
                int frames = Math.Min(read / channels, mono.Length - filled);
                MixDown(buffer, channels, mono, filled, frames);
                filled += frames;
                if (filled >= sampleRate * SecondsDecodedBeforePlaying) playable.TrySetResult((mono, sampleRate));
            }
            playable.TrySetResult((filled > 0 ? mono : Array.Empty<float>(), sampleRate));
        }

        private static (float[] Mono, int SampleRate) ReadWav(string path) =>
            WavPcm.TryDecode(File.ReadAllBytes(path), out float[] samples, out int sampleRate, out int channels)
                ? (ToMono(samples, channels), sampleRate)
                : (Array.Empty<float>(), 0);

        private static void MixDown(float[] interleaved, int channels, float[] mono, int offset, int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                float sum = 0f;
                for (int channel = 0; channel < channels; channel++) sum += interleaved[frame * channels + channel];
                mono[offset + frame] = sum / channels;
            }
        }

        private static bool Is(string path, string extension) => string.Equals(Path.GetExtension(path), extension, StringComparison.OrdinalIgnoreCase);
    }
}
