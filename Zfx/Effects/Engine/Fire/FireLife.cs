// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine.Fire
{
    internal sealed class FireLife
    {
        private const float KindledAt = 0.25f;
        private const float KindleRate = 0.085f;
        private const float CatchRate = 0.18f;
        private const float DyingRate = 0.14f;
        private const float HeatingRate = 0.08f;
        private const float CoolingRate = 1f / 40f;
        private const float SteadySmoke = 0.3f;
        private const float KindlingSmoke = 0.75f;
        private const float DyingSmoke = 0.9f;

        private readonly float pace;
        private bool begun;

        internal FireLife(float pace) => this.pace = pace;

        internal float Flame { get; private set; }

        internal float Coals { get; private set; }

        internal float Smoke { get; private set; }

        internal bool IsCold => Flame <= 0f && Coals <= 0f;

        internal FireStage Stage { get; private set; }

        internal void Step(bool lit, float deltaTime)
        {
            if (!begun)
            {
                begun = true;
                Flame = Coals = lit ? 1f : 0f;
            }
            float step = deltaTime * pace;
            if (lit)
            {
                Flame = Math.Min(1f, Flame + (Flame < KindledAt ? KindleRate : CatchRate) * step);
                Coals = Math.Min(1f, Coals + HeatingRate * step);
            }
            else
            {
                Flame = Math.Max(0f, Flame - DyingRate * step);
                if (Flame <= 0f) Coals = Math.Max(0f, Coals - CoolingRate * step);
            }
            Stage = StageNow(lit);
            Smoke = SmokeNow();
        }

        private FireStage StageNow(bool lit)
        {
            if (lit) return Flame < KindledAt ? FireStage.Kindling : Flame < 1f ? FireStage.Catching : FireStage.Burning;
            if (Flame > 0f) return FireStage.Dying;
            return Coals > 0f ? FireStage.Smouldering : FireStage.Cold;
        }

        private float SmokeNow() => Stage switch
        {
            FireStage.Cold => 0f,
            FireStage.Kindling => KindlingSmoke * Flame / KindledAt,
            FireStage.Catching => KindlingSmoke + (SteadySmoke - KindlingSmoke) * (Flame - KindledAt) / (1f - KindledAt),
            FireStage.Burning => SteadySmoke,
            FireStage.Dying => DyingSmoke + (SteadySmoke - DyingSmoke) * Flame,
            _ => DyingSmoke * Coals
        };
    }
}
