// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Runtime.CompilerServices;
using Photon.Voice.Unity;
using Zetori.Shared.Audio;

namespace Zetori.Player.Voice
{
    internal sealed class VoiceFeed
    {
        private static readonly ConditionalWeakTable<Speaker, VoiceFeed> feeds = new ConditionalWeakTable<Speaker, VoiceFeed>();

        private readonly object gate = new object();
        private int frames;
        private float peak;

        internal static VoiceFeed Of(Speaker speaker) => feeds.GetOrCreateValue(speaker);

        internal void Add(float[] samples)
        {
            float loudest = SampleLevels.Peak(samples, 0, samples.Length);
            lock (gate)
            {
                frames++;
                peak = Math.Max(peak, loudest);
            }
        }

        internal (int Frames, float Peak) Total()
        {
            lock (gate) return (frames, peak);
        }
    }
}
