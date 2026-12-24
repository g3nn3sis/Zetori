// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.InGame.Companions.Figures
{
    internal sealed class FigureWave
    {
        internal const float Seconds = 3f;
        private const float RaiseSeconds = 0.5f;
        private const float LowerSeconds = 0.6f;
        private const float ElbowDelay = 0.07f;
        private const float HandDelay = 0.13f;
        private const float SwingsPerSecond = 1.65f;
        private const float HandLag = 0.09f;
        private const float FingerLag = 0.17f;

        private float clock = Seconds;

        public bool Waving => clock < Seconds;

        public float ShoulderWeight => Weight(0f);

        public float ElbowWeight => Weight(ElbowDelay);

        public float HandWeight => Weight(HandDelay);

        public float ArmSwing => Swing(0f);

        public float HandSwing => Swing(HandLag);

        public float FingerSwing => Swing(FingerLag);

        public void Start() => clock = 0f;

        public void Stop() => clock = Seconds;

        public void Step(float deltaTime) => clock = Math.Min(Seconds, clock + deltaTime);

        private float Weight(float delay) => Waving ? Easing.SmoothStep((clock - delay) / RaiseSeconds) * Easing.SmoothStep((Seconds - clock) / (LowerSeconds - delay)) : 0f;

        private float Swing(float lag) => (float)Math.Sin((clock - lag) * SwingsPerSecond * 2.0 * Math.PI) * ShoulderWeight;
    }
}
