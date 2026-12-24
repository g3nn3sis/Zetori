// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Speech;
using Zetori.Replay.Export;
using Zetori.Replay.Export.Spatial;
using Zetori.Replay.Voice;
using Zetori.Shared.Audio;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Replay.Export
{
    public sealed class AudioMixdownTests
    {
        private static RenderClock Clock(params RenderRange[] ranges) => new RenderClock(ranges, 60, 0);

        private static float[] Level(float value, int count) => Enumerable.Repeat(value, count).ToArray();

        private static float[] Render(AudioMixdown mix, int chunk = 4096)
        {
            var mixed = new List<float>();
            var buffer = new float[chunk * mix.Channels];
            for (int frames = mix.Read(buffer); frames > 0; frames = mix.Read(buffer))
                mixed.AddRange(buffer.Take(frames * mix.Channels));
            return mixed.ToArray();
        }

        [Theory]
        [InlineData(24, 2000)]
        [InlineData(30, 1600)]
        [InlineData(60, 800)]
        [InlineData(120, 400)]
        public void EveryVideoFrameGetsItsExactShareOfAudio(int fps, int perFrame)
        {
            var clock = new RenderClock(new[] { new RenderRange(0.0, 0.333), new RenderRange(2.0, 2.777) }, fps, 0);
            var mix = new AudioMixdown(clock, Array.Empty<IMixClip>());

            float[] mixed = Render(mix);

            Assert.Equal(clock.TotalFrames * (long)perFrame, mix.TotalFrames);
            Assert.Equal(mix.TotalFrames, mixed.Length);
            Assert.All(mixed, sample => Assert.Equal(0f, sample));
        }

        [Fact]
        public void ClipsStartAtTheirTimestamp()
        {
            var clip = new PcmClip(1.25, Level(0.5f, 480), 48000, 1, 1f);

            float[] mixed = Render(new AudioMixdown(Clock(new RenderRange(1.0, 2.0)), new IMixClip[] { clip }));

            Assert.Equal(12000, Array.FindIndex(mixed, sample => sample != 0f));
            Assert.Equal(12479, Array.FindLastIndex(mixed, sample => sample != 0f));
        }

        [Fact]
        public void OtherSampleRatesAreResampledLinearly()
        {
            var clip = new PcmClip(0.0, new[] { 0f, 0.4f, 0.2f }, 24000, 1, 1f);

            float[] mixed = Render(new AudioMixdown(Clock(new RenderRange(0.0, 0.1)), new IMixClip[] { clip }));

            float[] expected = { 0f, 0.2f, 0.4f, 0.3f, 0.2f, 0.2f, 0f };
            for (int i = 0; i < expected.Length; i++) Assert.Equal(expected[i], mixed[i], 5);
        }

        [Fact]
        public void SourcesAreSummedWithTheirGainsAndSoftClipped()
        {
            var clips = new IMixClip[]
            {
                new PcmClip(0.0, Level(0.5f, 48000), 48000, 1, 0.5f),
                new PcmClip(0.5, Level(0.9f, 24000), 48000, 1, 2f),
                new PcmClip(0.0, Level(0.9f, 48000), 48000, 1, 0f)
            };

            float[] mixed = Render(new AudioMixdown(Clock(new RenderRange(0.0, 1.0)), clips));

            Assert.Equal(0.25f, mixed[0], 5);
            Assert.Equal(SampleLevels.SoftClip(2.05f), mixed[30000], 5);
            Assert.InRange(mixed.Max(), 0.99f, 1f);
        }

        [Fact]
        public void StereoSourcesKeepTheirSidesAndMonoSourcesFillBoth()
        {
            var clips = new IMixClip[]
            {
                new PcmClip(0.0, new[] { 0.2f, -0.2f, 0.2f, -0.2f }, 48000, 2, 1f),
                new PcmClip(0.0, Level(0.1f, 2), 48000, 1, 1f)
            };
            var mix = new AudioMixdown(Clock(new RenderRange(0.0, 0.1)), clips);

            float[] mixed = Render(mix);

            Assert.Equal(2, mix.Channels);
            Assert.Equal(9600, mixed.Length);
            Assert.Equal(0.3f, mixed[0], 5);
            Assert.Equal(-0.1f, mixed[1], 5);
        }

        [Fact]
        public void AMonoMixAveragesStereoSources()
        {
            var clip = new PcmClip(0.0, new[] { 0.6f, 0.2f }, 48000, 2, 1f);

            float[] mixed = Render(new AudioMixdown(Clock(new RenderRange(0.0, 0.1)), new IMixClip[] { clip }, channels: 1));

            Assert.Equal(4800, mixed.Length);
            Assert.Equal(0.4f, mixed[0], 5);
        }

        [Fact]
        public void TheReplayVoicesMakeAMonoMix()
        {
            var segment = new VoiceSegment(0.5f, 48000);
            segment.Append(Level(0.5f, 4800), 4800);

            var mix = new AudioMixdown(Clock(new RenderRange(0.0, 1.0)), new IMixClip[] { new VoiceClip(segment, 1f) });
            float[] mixed = Render(mix);

            Assert.Equal(1, mix.Channels);
            Assert.Equal(0f, mixed[23999]);
            Assert.Equal(0.5f, mixed[24000], 3);
            Assert.Equal(0f, mixed[28800]);
        }

        [Fact]
        public void EveryRangeIsMixedInOrderWhateverTheChunkSize()
        {
            IMixClip[] Clips() => new IMixClip[]
            {
                new PcmClip(0.95, Level(0.25f, 9600), 48000, 1, 1f),
                new PcmClip(5.0, Level(0.5f, 4800), 48000, 1, 1f)
            };
            var ranges = new[] { new RenderRange(5.0, 5.5), new RenderRange(1.0, 1.5), new RenderRange(5.0, 5.5) };

            float[] whole = Render(new AudioMixdown(Clock(ranges), Clips()), 96000);
            float[] pieces = Render(new AudioMixdown(Clock(ranges), Clips()), 77);

            Assert.Equal(72000, whole.Length);
            Assert.Equal(whole, pieces);
            Assert.Equal(0.5f, whole[0]);
            Assert.Equal(0.25f, whole[24000]);
            Assert.Equal(0.5f, whole[48000]);
        }

        [Fact]
        public void WritesAWavFileOfTheWholeMix()
        {
            var clip = new PcmClip(0.0, Level(0.5f, 48000), 48000, 1, 1f);
            using var stream = new MemoryStream();

            new AudioMixdown(Clock(new RenderRange(0.0, 0.5)), new IMixClip[] { clip }).WriteWav(stream);

            Assert.True(WavPcm.TryDecode(stream.ToArray(), out float[] samples, out int sampleRate, out int channels));
            Assert.Equal((48000, 1, 24000), (sampleRate, channels, samples.Length));
            Assert.All(samples, sample => Assert.Equal(0.5f, sample, 3));
        }

        [Fact]
        public void CancellingStopsTheFile()
        {
            using var stream = new MemoryStream();
            var mix = new AudioMixdown(Clock(new RenderRange(0.0, 1.0)), Array.Empty<IMixClip>());

            Assert.Throws<OperationCanceledException>(() => mix.WriteWav(stream, new CancellationToken(canceled: true)));
        }

        [Fact]
        public void RejectsMoreThanTwoChannelsAndUselessBuffers()
        {
            RenderClock clock = Clock(new RenderRange(0.0, 1.0));

            Assert.Throws<ArgumentOutOfRangeException>(() => new AudioMixdown(clock, Array.Empty<IMixClip>(), 6));
            Assert.Throws<ArgumentException>(() => new AudioMixdown(clock, Array.Empty<IMixClip>(), 2).Read(new float[1]));
        }

        private static AudioEmitter At(float x)
        {
            var path = new MotionTrack();
            path.Add(0.0, new Float3(x, 0f, 0f));
            return new AudioEmitter(path, AudioFalloff.Sampled(1f, new[] { 0f }, new[] { 1f }));
        }

        private static ListenerTrack Facing(params (double Time, float Right)[] turns)
        {
            var listener = new ListenerTrack();
            foreach ((double time, float right) in turns) listener.Add(time, Float3.Zero, new Float3(right, 0f, 0f));
            return listener;
        }

        private static float[] Ear(float[] stereo, int ear) => stereo.Where((_, index) => index % 2 == ear).ToArray();

        [Fact]
        public void APlacedSoundIsPannedTowardsWhereItIs()
        {
            var clip = new PcmClip(0.0, Level(0.5f, 4800), 48000, 1, 1f, At(5f));

            var mix = new AudioMixdown(Clock(new RenderRange(0.0, 0.1)), new IMixClip[] { clip }, listener: Facing((0.0, 1f)));
            float[] mixed = Render(mix);

            Assert.Equal(2, mix.Channels);
            Assert.All(Ear(mixed, 0), sample => Assert.True(Math.Abs(sample) < 0.1f));
            Assert.All(Ear(mixed, 1).Take(4800), sample => Assert.True(sample > 0.5f));
        }

        [Fact]
        public void TurningTheCameraRoundSwapsTheEars()
        {
            var clip = new PcmClip(0.0, Level(0.5f, 48000), 48000, 1, 1f, At(5f));
            ListenerTrack listener = Facing((0.0, 1f), (0.4, 1f), (0.6, -1f));

            float[] mixed = Render(new AudioMixdown(Clock(new RenderRange(0.0, 1.0)), new IMixClip[] { clip }, listener: listener));

            Assert.True(mixed[2 * 4800 + 1] > mixed[2 * 4800]);
            Assert.True(mixed[2 * 43200] > mixed[2 * 43200 + 1]);
        }

        [Fact]
        public void TheCameraIsHeardInVideoTimeAndThePlayerInReplayTime()
        {
            var path = new MotionTrack();
            path.Add(10.0, new Float3(-5f, 0f, 0f));
            path.Add(10.1, new Float3(5f, 0f, 0f));
            var emitter = new AudioEmitter(path, AudioFalloff.Sampled(1f, new[] { 0f }, new[] { 1f }));
            var clip = new PcmClip(10.0, Level(0.5f, 48000), 48000, 1, 1f, emitter);
            ListenerTrack listener = Facing((0.0, 1f), (0.2, 1f));

            float[] mixed = Render(new AudioMixdown(Clock(new RenderRange(10.0, 10.2)), new IMixClip[] { clip }, listener: listener));

            Assert.True(mixed[0] > mixed[1]);
            Assert.True(mixed[2 * 9000 + 1] > mixed[2 * 9000]);
        }

        [Fact]
        public void ASoundWithoutAPlaceStaysCentredBesidePlacedOnes()
        {
            var placed = new PcmClip(0.5, Level(0.5f, 480), 48000, 1, 1f, At(5f));
            var plain = new PcmClip(0.0, Level(0.25f, 480), 48000, 1, 1f);

            float[] mixed = Render(new AudioMixdown(Clock(new RenderRange(0.0, 1.0)), new IMixClip[] { placed, plain }, listener: Facing((0.0, 1f))));

            Assert.Equal(mixed[0], mixed[1]);
            Assert.True(mixed[0] > 0f);
        }

        [Fact]
        public void APlacedStereoSoundIsFoldedBeforeItIsPanned()
        {
            float[] samples = Enumerable.Range(0, 960).Select(index => index % 2 == 0 ? 0.6f : 0.2f).ToArray();
            var clip = new PcmClip(0.0, samples, 48000, 2, 1f, At(0f));

            float[] mixed = Render(new AudioMixdown(Clock(new RenderRange(0.0, 0.1)), new IMixClip[] { clip }, listener: Facing((0.0, 1f))));

            Assert.Equal(mixed[0], mixed[1], 4);
            Assert.Equal(SampleLevels.SoftClip(0.4f), mixed[0], 3);
        }

        [Fact]
        public void PlacedSoundIsTheSameHoweverItIsRead()
        {
            var ranges = new[] { new RenderRange(0.0, 0.5), new RenderRange(0.6, 1.1) };
            ListenerTrack listener = Facing((0.0, 1f), (0.3, -1f), (0.9, 1f));
            IMixClip[] Clips() => new IMixClip[] { new PcmClip(0.1, Level(0.5f, 48000), 48000, 1, 1f, At(5f)) };

            float[] whole = Render(new AudioMixdown(Clock(ranges), Clips(), listener: listener), 96000);
            float[] pieces = Render(new AudioMixdown(Clock(ranges), Clips(), listener: listener), 77);

            Assert.Equal(whole, pieces);
        }
    }
}
