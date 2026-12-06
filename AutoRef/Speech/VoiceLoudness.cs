// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;

namespace Zetori.AutoRef.Speech
{
    internal static class VoiceLoudness
    {
        private const float Drive = 2.5f;

        internal static void Boost(float[] samples)
        {
            float peak = 0f;
            foreach (float sample in samples) peak = Math.Max(peak, Math.Abs(sample));
            if (peak <= 0f) return;
            double ceiling = Math.Tanh(Drive);
            for (int i = 0; i < samples.Length; i++) samples[i] = (float)(Math.Tanh(samples[i] / peak * Drive) / ceiling);
        }
    }
}
