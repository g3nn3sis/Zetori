// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;

namespace Zetori.Player.Performance
{
    internal sealed class FrameRateSample
    {
        internal const float Seconds = 60f;
        private const float LongestFrame = 1f;

        private readonly string situation;
        private int frames;
        private double elapsed;
        private bool finished;

        internal FrameRateSample(string situation) => this.situation = situation;

        internal string? Add(float frameSeconds)
        {
            if (finished || frameSeconds <= 0f || frameSeconds > LongestFrame) return null;
            frames++;
            elapsed += frameSeconds;
            if (elapsed < Seconds) return null;
            finished = true;
            return string.Format(CultureInfo.InvariantCulture, "Frame rate {0}: {1:0} FPS on average over {2:0} s.", situation, frames / elapsed, elapsed);
        }
    }
}
