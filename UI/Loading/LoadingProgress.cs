// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Loading
{
    internal sealed class LoadingProgress
    {
        private readonly float minimumSeconds;
        private readonly float continueAfterSeconds;
        private readonly float readyHoldSeconds;
        private const float LongestStep = 0.1f;

        private float elapsed;
        private float readyFor;

        public LoadingProgress(float minimumSeconds = 2f, float continueAfterSeconds = 15f, float readyHoldSeconds = 0.5f)
        {
            if (!(minimumSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(minimumSeconds));
            if (!(continueAfterSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(continueAfterSeconds));
            if (!(readyHoldSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(readyHoldSeconds));
            this.minimumSeconds = minimumSeconds;
            this.continueAfterSeconds = continueAfterSeconds;
            this.readyHoldSeconds = readyHoldSeconds;
        }

        public bool Finished { get; private set; }

        public bool CanContinue => !Finished && elapsed >= continueAfterSeconds;

        public void Tick(float dt, bool ready, bool continueRequested = false)
        {
            if (Finished) return;
            elapsed += Math.Max(dt, 0f);
            readyFor = ready ? readyFor + Math.Min(Math.Max(dt, 0f), LongestStep) : 0f;
            Finished = (elapsed >= minimumSeconds && ready && readyFor >= readyHoldSeconds) || (CanContinue && continueRequested);
        }
    }
}
