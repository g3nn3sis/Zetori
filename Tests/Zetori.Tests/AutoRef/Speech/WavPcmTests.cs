// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using Xunit;
using Zetori.AutoRef.Speech;

namespace Zetori.Tests.AutoRef.Speech
{
    public sealed class WavPcmTests
    {
        private const ushort PcmFormat = 1;
        private const ushort FloatFormat = 3;
        private const int SampleRate = 22050;

        private static readonly short[] Samples = { 0, 16384, -32768 };

        [Fact]
        public void DecodesMono16()
        {
            byte[] wav = BuildWav(PcmFormat, 16, includeList: false);
            Assert.Equal(44 + Samples.Length * 2, wav.Length);
            Assert.True(WavPcm.TryDecode(wav, out float[] samples, out int sampleRate, out int channels));
            Assert.Equal(new[] { 0f, 0.5f, -1f }, samples);
            Assert.Equal(SampleRate, sampleRate);
            Assert.Equal(1, channels);
        }

        [Fact]
        public void SkipsListChunk()
        {
            byte[] wav = BuildWav(PcmFormat, 16, includeList: true);
            Assert.True(WavPcm.TryDecode(wav, out float[] samples, out int sampleRate, out int channels));
            Assert.Equal(new[] { 0f, 0.5f, -1f }, samples);
            Assert.Equal(SampleRate, sampleRate);
            Assert.Equal(1, channels);
        }

        [Fact]
        public void RejectsFloatFormat()
        {
            byte[] wav = BuildWav(FloatFormat, 32, includeList: false);
            Assert.False(WavPcm.TryDecode(wav, out _, out _, out _));
        }

        [Fact]
        public void RejectsTruncatedHeader()
        {
            byte[] wav = BuildWav(PcmFormat, 16, includeList: false);
            Assert.False(WavPcm.TryDecode(wav.Take(20).ToArray(), out _, out _, out _));
            Assert.False(WavPcm.TryDecode(Array.Empty<byte>(), out _, out _, out _));
        }

        [Fact]
        public void EncodesMono16ThatDecodesBack()
        {
            byte[] wav = WavPcm.Encode(new[] { 0f, 0.5f, -1f }, SampleRate);
            Assert.Equal(BuildWav(PcmFormat, 16, includeList: false), wav);
            Assert.True(WavPcm.TryDecode(wav, out float[] samples, out int sampleRate, out int channels));
            Assert.Equal(new[] { 0f, 0.5f, -1f }, samples);
            Assert.Equal(SampleRate, sampleRate);
            Assert.Equal(1, channels);
        }

        [Fact]
        public void EncodingClipsSamplesOutsideRange()
        {
            Assert.True(WavPcm.TryDecode(WavPcm.Encode(new[] { 1f, 2f, -2f }, SampleRate), out float[] samples, out _, out _));
            Assert.Equal(new[] { 32767f / 32768f, 32767f / 32768f, -1f }, samples);
        }

        private static byte[] BuildWav(ushort formatTag, ushort bitsPerSample, bool includeList)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream, Encoding.ASCII);
            byte[] data = Samples.SelectMany(BitConverter.GetBytes).ToArray();
            byte[] list = Encoding.ASCII.GetBytes("INFOISFT\u0005\0\0\0Test\0\0");
            int listChunkSize = includeList ? 8 + list.Length : 0;
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(4 + 24 + listChunkSize + 8 + data.Length);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write(formatTag);
            writer.Write((ushort)1);
            writer.Write(SampleRate);
            writer.Write(SampleRate * bitsPerSample / 8);
            writer.Write((ushort)(bitsPerSample / 8));
            writer.Write(bitsPerSample);
            if (includeList)
            {
                writer.Write(Encoding.ASCII.GetBytes("LIST"));
                writer.Write(list.Length);
                writer.Write(list);
            }
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(data.Length);
            writer.Write(data);
            writer.Flush();
            return stream.ToArray();
        }
    }
}
