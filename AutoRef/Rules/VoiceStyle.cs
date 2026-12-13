// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;

namespace Zetori.AutoRef.Rules
{
    internal readonly struct VoiceStyle : IEquatable<VoiceStyle>
    {
        private readonly string? voice;

        public VoiceStyle(string voice, int rate, float pitch, VoiceEffect effect)
        {
            this.voice = voice;
            Rate = rate;
            Pitch = pitch;
            Effect = effect;
        }

        public string Voice => voice ?? string.Empty;

        public int Rate { get; }

        public float Pitch { get; }

        public VoiceEffect Effect { get; }

        public static bool operator ==(VoiceStyle left, VoiceStyle right) => left.Equals(right);

        public static bool operator !=(VoiceStyle left, VoiceStyle right) => !left.Equals(right);

        public bool Equals(VoiceStyle other) =>
            string.Equals(Voice, other.Voice, StringComparison.Ordinal) && Rate == other.Rate && Pitch.Equals(other.Pitch) && Effect == other.Effect;

        public override bool Equals(object? obj) => obj is VoiceStyle other && Equals(other);

        public override int GetHashCode() => (Voice, Rate, Pitch, Effect).GetHashCode();
    }
}
