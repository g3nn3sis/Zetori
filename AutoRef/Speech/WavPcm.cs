// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;

namespace Zetori.AutoRef.Speech
{
    internal static class WavPcm
    {
        private const int RiffHeaderLength = 12;
        private const int ChunkHeaderLength = 8;
        private const int EncodedHeaderLength = 44;
        private const int EncodedChannels = 1;
        private const int FormatChunkMinimumLength = 16;
        private const int PcmFormatTag = 1;
        private const int SupportedBitsPerSample = 16;
        private const int BytesPerSample = 2;
        private const float SampleScale = 32768f;

        internal static bool TryDecode(byte[] wav, out float[] samples, out int sampleRate, out int channels)
        {
            samples = Array.Empty<float>();
            sampleRate = 0;
            channels = 0;
            if (!IsRiffWave(wav)) return false;
            bool hasFormat = false;
            int dataOffset = -1;
            int dataLength = 0;
            int offset = RiffHeaderLength;
            while (offset + ChunkHeaderLength <= wav.Length)
            {
                uint chunkLength = ReadUInt32(wav, offset + 4);
                int bodyOffset = offset + ChunkHeaderLength;
                int available = wav.Length - bodyOffset;
                int bodyLength = chunkLength > (uint)available ? available : (int)chunkLength;
                if (HasId(wav, offset, "fmt "))
                {
                    if (!TryReadFormat(wav, bodyOffset, bodyLength, out sampleRate, out channels)) return false;
                    hasFormat = true;
                }
                else if (HasId(wav, offset, "data"))
                {
                    dataOffset = bodyOffset;
                    dataLength = bodyLength;
                }
                long next = (long)bodyOffset + chunkLength + (chunkLength & 1);
                if (next > wav.Length) break;
                offset = (int)next;
            }
            if (!hasFormat || dataOffset < 0) return false;
            samples = DecodeSamples(wav, dataOffset, dataLength - dataLength % (BytesPerSample * channels));
            return true;
        }

        internal static byte[] Encode(float[] samples, int sampleRate)
        {
            int dataLength = samples.Length * BytesPerSample;
            using var stream = new MemoryStream(EncodedHeaderLength + dataLength);
            using var writer = new BinaryWriter(stream);
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(EncodedHeaderLength - ChunkHeaderLength + dataLength);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(FormatChunkMinimumLength);
            writer.Write((ushort)PcmFormatTag);
            writer.Write((ushort)EncodedChannels);
            writer.Write(sampleRate);
            writer.Write(sampleRate * EncodedChannels * BytesPerSample);
            writer.Write((ushort)(EncodedChannels * BytesPerSample));
            writer.Write((ushort)SupportedBitsPerSample);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataLength);
            foreach (float sample in samples) writer.Write(ToPcm(sample));
            writer.Flush();
            return stream.ToArray();
        }

        private static short ToPcm(float sample) => (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, sample * SampleScale));

        private static bool IsRiffWave(byte[] wav) =>
            wav.Length >= RiffHeaderLength && HasId(wav, 0, "RIFF") && HasId(wav, 8, "WAVE");

        private static bool TryReadFormat(byte[] wav, int offset, int length, out int sampleRate, out int channels)
        {
            sampleRate = 0;
            channels = 0;
            if (length < FormatChunkMinimumLength) return false;
            int formatTag = ReadUInt16(wav, offset);
            int bitsPerSample = ReadUInt16(wav, offset + 14);
            if (formatTag != PcmFormatTag || bitsPerSample != SupportedBitsPerSample) return false;
            channels = ReadUInt16(wav, offset + 2);
            uint rate = ReadUInt32(wav, offset + 4);
            if (channels <= 0 || rate == 0 || rate > int.MaxValue) return false;
            sampleRate = (int)rate;
            return true;
        }

        private static float[] DecodeSamples(byte[] wav, int offset, int length)
        {
            var samples = new float[length / BytesPerSample];
            for (int i = 0; i < samples.Length; i++)
            {
                short value = (short)ReadUInt16(wav, offset + i * BytesPerSample);
                samples[i] = value / SampleScale;
            }
            return samples;
        }

        private static bool HasId(byte[] wav, int offset, string id)
        {
            for (int i = 0; i < id.Length; i++)
            {
                if (wav[offset + i] != id[i]) return false;
            }
            return true;
        }

        private static int ReadUInt16(byte[] wav, int offset) => wav[offset] | (wav[offset + 1] << 8);

        private static uint ReadUInt32(byte[] wav, int offset) =>
            (uint)(wav[offset] | (wav[offset + 1] << 8) | (wav[offset + 2] << 16) | (wav[offset + 3] << 24));
    }
}
