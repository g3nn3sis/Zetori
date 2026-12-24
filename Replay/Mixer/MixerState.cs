// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;

namespace Zetori.Replay.Mixer
{
    internal sealed class MixerState
    {
        private const float NormalisedPeak = -3f;
        private const float MaximumBoost = 12f;

        private readonly Dictionary<int, MixerChannel> players = new Dictionary<int, MixerChannel>();
        private int soloed;

        internal MixerChannel Master { get; } = new MixerChannel();

        internal MixerChannel Effects { get; } = new MixerChannel();

        internal bool Normalise { get; set; }

        internal IReadOnlyDictionary<int, MixerChannel> Players => players;

        internal bool IsDefault => !Normalise && Master.IsDefault && Effects.IsDefault && players.Values.All(channel => channel.IsDefault);

        internal MixerChannel Player(int actor)
        {
            if (!players.TryGetValue(actor, out MixerChannel channel)) players[actor] = channel = new MixerChannel();
            return channel;
        }

        internal void SetSolo(MixerChannel channel, bool solo)
        {
            channel.Solo = solo;
            CountSolos();
        }

        internal void Reset(MixerChannel channel)
        {
            channel.Reset();
            CountSolos();
        }

        internal void ResetAll()
        {
            players.Clear();
            Master.Reset();
            Effects.Reset();
            Normalise = false;
            soloed = 0;
        }

        internal void CountSolos()
        {
            soloed = Effects.Solo ? 1 : 0;
            foreach (MixerChannel channel in players.Values)
                if (channel.Solo) soloed++;
        }

        internal float Gain(MixerChannel channel)
        {
            if (channel.Muted || Master.Muted || (soloed > 0 && !channel.Solo)) return 0f;
            return channel.Volume * Master.Volume;
        }

        internal float PlayerGain(int actor, float recordedPeak) =>
            Gain(Player(actor)) * (Normalise ? NormalisingGain(recordedPeak) : 1f);

        internal static float NormalisingGain(float recordedPeak)
        {
            if (recordedPeak <= 0f) return 1f;
            float boost = NormalisedPeak - Decibels.FromGain(recordedPeak);
            return Decibels.ToGain(Math.Min(MaximumBoost, boost));
        }
    }
}
