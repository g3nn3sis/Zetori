// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;

namespace Zetori.Replay.Export
{
    internal sealed class WavWriter : IDisposable
    {
        internal const int BytesPerSample = 2;
        private const int HeaderBytes = 44;
        private const int ChunkHeaderBytes = 8;
        private const int FormatChunkBytes = 16;
        private const short PcmFormatTag = 1;
        private const long MaximumDataBytes = uint.MaxValue - HeaderBytes;

        private readonly BinaryWriter writer;
        private readonly long origin;
        private readonly int sampleRate;
        private readonly int channels;
        private byte[] bytes = Array.Empty<byte>();
        private bool closed;

        internal WavWriter(Stream stream, int sampleRate, int channels)
        {
            if (!stream.CanSeek) throw new ArgumentException("A WAV file needs a seekable stream.", nameof(stream));
            this.sampleRate = sampleRate;
            this.channels = channels;
            origin = stream.Position;
            writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true);
            WriteHeader(0L);
        }

        internal long FramesWritten { get; private set; }

        internal void Write(float[] samples, int frames)
        {
            int count = frames * channels;
            if ((FramesWritten + frames) * channels * BytesPerSample > MaximumDataBytes)
                throw new InvalidOperationException("The audio is too long for a WAV file.");
            if (bytes.Length < count * BytesPerSample) bytes = new byte[count * BytesPerSample];
            for (int i = 0; i < count; i++)
            {
                short value = (short)Math.Round(Math.Max(-1f, Math.Min(1f, samples[i])) * short.MaxValue);
                bytes[i * BytesPerSample] = (byte)value;
                bytes[i * BytesPerSample + 1] = (byte)(value >> 8);
            }
            writer.Write(bytes, 0, count * BytesPerSample);
            FramesWritten += frames;
        }

        public void Dispose()
        {
            if (closed) return;
            closed = true;
            using (writer)
            {
                long end = writer.BaseStream.Position;
                writer.BaseStream.Position = origin;
                WriteHeader(FramesWritten * channels * BytesPerSample);
                writer.BaseStream.Position = end;
            }
        }

        private void WriteHeader(long dataBytes)
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write((uint)(HeaderBytes - ChunkHeaderBytes + dataBytes));
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(FormatChunkBytes);
            writer.Write(PcmFormatTag);
            writer.Write((short)channels);
            writer.Write(sampleRate);
            writer.Write(sampleRate * channels * BytesPerSample);
            writer.Write((short)(channels * BytesPerSample));
            writer.Write((short)(BytesPerSample * 8));
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write((uint)dataBytes);
        }
    }
}
