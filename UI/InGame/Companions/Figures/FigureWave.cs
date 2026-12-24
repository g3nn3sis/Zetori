// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.InGame.Companions.Figures
{
    internal sealed class FigureWave
    {
        internal const float Seconds = 2.6f;
        private const float RaiseSeconds = 0.4f;
        private const float LowerSeconds = 0.55f;
        private const float SwingsPerSecond = 1.8f;

        private float clock = Seconds;

        public bool Waving => clock < Seconds;

        public float Weight => Waving ? Easing.SmoothStep(clock / RaiseSeconds) * Easing.SmoothStep((Seconds - clock) / LowerSeconds) : 0f;

        public float Swing => (float)Math.Sin(clock * SwingsPerSecond * 2.0 * Math.PI);

        public void Start() => clock = 0f;

        public void Stop() => clock = Seconds;

        public void Step(float deltaTime) => clock = Math.Min(Seconds, clock + deltaTime);
    }
}
