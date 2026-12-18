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
        private const float BarSpeed = 14f;
        private const float BarCeilingBeforeReady = 0.95f;

        private float elapsed;
        private float readyFor;

        public LoadingProgress(float minimumSeconds = 0.3f, float continueAfterSeconds = 15f, float readyHoldSeconds = 0.2f)
        {
            if (!(minimumSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(minimumSeconds));
            if (!(continueAfterSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(continueAfterSeconds));
            if (!(readyHoldSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(readyHoldSeconds));
            this.minimumSeconds = minimumSeconds;
            this.continueAfterSeconds = continueAfterSeconds;
            this.readyHoldSeconds = readyHoldSeconds;
        }

        public bool Finished { get; private set; }

        public float Shown { get; private set; }

        public bool CanContinue => !Finished && elapsed >= continueAfterSeconds;

        public void Tick(float dt, bool ready, bool continueRequested = false, float completion = 0f)
        {
            if (Finished) return;
            elapsed += Math.Max(dt, 0f);
            Follow(Math.Max(dt, 0f), ready ? 1f : Math.Min(Math.Max(completion, 0f), BarCeilingBeforeReady));
            readyFor = ready ? readyFor + Math.Min(Math.Max(dt, 0f), LongestStep) : 0f;
            Finished = (elapsed >= minimumSeconds && ready && readyFor >= readyHoldSeconds) || (CanContinue && continueRequested);
        }

        private void Follow(float dt, float target) => Shown = Math.Max(Shown, Shown + (target - Shown) * Math.Min(1f, dt * BarSpeed));
    }
}
