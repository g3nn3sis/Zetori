// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Replay.Mixer
{
    internal sealed class MixerGain : MonoBehaviour
    {
        private volatile float target = 1f;
        private float applied = 1f;
        private float peak;

        internal float Target { set => target = value; }

        internal float TakePeak() => Interlocked.Exchange(ref peak, 0f);

        private void OnAudioFilterRead(float[] data, int channels)
        {
            float goal = target;
            float highest = GainRamp.Apply(data, channels, applied, goal);
            applied = goal;
            if (highest > peak) peak = highest;
        }
    }
}
