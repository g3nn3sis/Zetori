// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Mixer;
using Zetori.Replay.Storage;

namespace Zetori.Tests.Replay.Mixer
{
    public sealed class MixerFileTests : IDisposable
    {
        private readonly string root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;

        private string Target => Path.Combine(root, "match.gcmix");

        [Fact]
        public void KeepsEveryChannel()
        {
            var saved = new MixerState { Normalise = true };
            saved.Master.Volume = 0.5f;
            saved.Effects.Muted = true;
            saved.Player(3).Volume = 1.75f;
            saved.SetSolo(saved.Player(3), true);
            Assert.True(MixerFile.Write(Target, saved));

            var loaded = new MixerState();
            Assert.Equal(SidecarState.Loaded, MixerFile.Read(Target, loaded));
            Assert.True(loaded.Normalise);
            Assert.Equal(0.5f, loaded.Master.Volume);
            Assert.True(loaded.Effects.Muted);
            Assert.Equal(1.75f, loaded.Player(3).Volume);
            Assert.True(loaded.Player(3).Solo);
            Assert.Equal(0f, loaded.Gain(loaded.Player(4)));
        }

        [Fact]
        public void ADamagedFileLeavesTheStateAlone()
        {
            File.WriteAllText(Target, "not a mixer");
            var state = new MixerState();
            state.Master.Volume = 0.25f;
            Assert.Equal(SidecarState.Damaged, MixerFile.Read(Target, state));
            Assert.Equal(0.25f, state.Master.Volume);
        }

        [Fact]
        public void AMissingFileIsNotAnError() =>
            Assert.Equal(SidecarState.Missing, MixerFile.Read(Target, new MixerState()));

        [Fact]
        public void RampReachesTheTargetWithoutChangingUnityGain()
        {
            float[] untouched = { 0.9f, -0.9f, 0.9f, -0.9f };
            Assert.Equal(0.9f, GainRamp.Apply(untouched, 2, 1f, 1f));
            Assert.Equal(new[] { 0.9f, -0.9f, 0.9f, -0.9f }, untouched);

            float[] faded = { 1f, 1f, 1f, 1f };
            GainRamp.Apply(faded, 1, 1f, 0f);
            Assert.Equal(new[] { 0.75f, 0.5f, 0.25f, 0f }, faded);
        }

        [Fact]
        public void BoostedSoundNeverClips()
        {
            float[] loud = { 0.9f, -0.9f };
            Assert.InRange(GainRamp.Apply(loud, 1, 2f, 2f), 0.8f, 1f);
            Assert.All(loud, sample => Assert.InRange(sample, -1f, 1f));
        }

        public void Dispose() => Directory.Delete(root, true);
    }
}
