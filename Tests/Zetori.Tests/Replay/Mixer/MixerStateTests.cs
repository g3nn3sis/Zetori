// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Mixer;
using Zetori.Shared;

namespace Zetori.Tests.Replay.Mixer
{
    public sealed class MixerStateTests
    {
        [Fact]
        public void SoloSilencesEveryOtherChannel()
        {
            var mixer = new MixerState();
            mixer.Player(1).Volume = 0.5f;
            mixer.SetSolo(mixer.Player(2), true);
            Assert.Equal(0f, mixer.Gain(mixer.Player(1)));
            Assert.Equal(1f, mixer.Gain(mixer.Player(2)));
            Assert.Equal(0f, mixer.Gain(mixer.Effects));
            mixer.SetSolo(mixer.Player(2), false);
            Assert.Equal(0.5f, mixer.Gain(mixer.Player(1)));
        }

        [Fact]
        public void MuteWinsOverSoloAndTheMasterScalesEverything()
        {
            var mixer = new MixerState();
            mixer.Master.Volume = 0.5f;
            mixer.Player(1).Volume = 5f;
            Assert.Equal(1f, mixer.Gain(mixer.Player(1)));
            mixer.Player(1).Muted = true;
            mixer.SetSolo(mixer.Player(1), true);
            Assert.Equal(0f, mixer.Gain(mixer.Player(1)));
        }

        [Fact]
        public void ResettingASoloedChannelBringsTheOthersBack()
        {
            var mixer = new MixerState();
            mixer.SetSolo(mixer.Player(2), true);
            mixer.Reset(mixer.Player(2));
            Assert.Equal(1f, mixer.Gain(mixer.Player(1)));
            Assert.True(mixer.IsDefault);
        }

        [Fact]
        public void NormalisingRaisesAQuietVoiceByNoMoreThanTheLimit()
        {
            var mixer = new MixerState { Normalise = true };
            Assert.Equal(-3f, Decibels.FromGain(0.5f * mixer.PlayerGain(1, 0.5f)), 2);
            Assert.Equal(12f, Decibels.FromGain(mixer.PlayerGain(1, 0.01f)), 2);
            Assert.Equal(1f, mixer.PlayerGain(1, 0f));
        }

        [Fact]
        public void ResetAllForgetsEveryChange()
        {
            var mixer = new MixerState { Normalise = true };
            mixer.Player(3).Muted = true;
            mixer.Master.Volume = 0.2f;
            mixer.ResetAll();
            Assert.True(mixer.IsDefault);
            Assert.Empty(mixer.Players);
        }
    }
}
