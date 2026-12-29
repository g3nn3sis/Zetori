// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects.Engine;

namespace Zetori.Tests.Zfx.Effects.Engine
{
    public sealed class EffectBudgetTests
    {
        private const float Target = 1f / 60f;

        [Fact]
        public void NearEffectsAreWholeFarOnesThinnerAndDistantOnesGone()
        {
            Assert.Equal(1f, EffectBudget.Near(2f, 30f));
            float middle = EffectBudget.Near(18f, 30f);
            Assert.InRange(middle, 0.3f, 0.9f);
            Assert.True(EffectBudget.Near(25f, 30f) < middle);
            Assert.Equal(0f, EffectBudget.Near(30f, 30f));
        }

        [Fact]
        public void SlowFramesLowerTheDetailAndQuickOnesBringItBack()
        {
            var budget = new EffectBudget();
            Run(budget, 0.03f, 400);
            float lowered = budget.Detail;
            Assert.InRange(lowered, 0.3f, 0.5f);
            Run(budget, Target, 4000);
            Assert.Equal(1f, budget.Detail, 3);
        }

        [Fact]
        public void ASingleHitchChangesNothing()
        {
            var budget = new EffectBudget();
            Run(budget, Target, 100);
            budget.Observe(0.4f, Target);
            Assert.Equal(1f, budget.Detail);
        }

        private static void Run(EffectBudget budget, float frame, int frames)
        {
            for (int i = 0; i < frames; i++) budget.Observe(frame, Target);
        }
    }
}
