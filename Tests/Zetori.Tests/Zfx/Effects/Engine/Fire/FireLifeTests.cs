// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects.Engine.Fire;

namespace Zetori.Tests.Zfx.Effects.Engine.Fire
{
    public sealed class FireLifeTests
    {
        private const float Frame = 1f / 60f;

        private readonly FireLife life = new FireLife(1f);

        [Fact]
        public void AFireAlreadyBurningIsShownBurning()
        {
            life.Step(true, Frame);
            Assert.Equal(FireStage.Burning, life.Stage);
            Assert.Equal(1f, life.Flame);
        }

        [Fact]
        public void AColdFireDrawsNothing()
        {
            life.Step(false, Frame);
            Assert.True(life.IsCold);
            Assert.Equal(0f, life.Smoke);
        }

        [Fact]
        public void AFireGoesThroughEveryStage()
        {
            life.Step(false, Frame);
            Assert.Equal(new[] { FireStage.Kindling, FireStage.Catching, FireStage.Burning }, Stages(true, 12f));
            Assert.Equal(new[] { FireStage.Dying, FireStage.Smouldering, FireStage.Cold }, Stages(false, 60f));
        }

        [Fact]
        public void ADyingFireSmokesMoreThanASteadyOne()
        {
            life.Step(true, Frame);
            float steady = life.Smoke;
            Stages(false, 6.5f);
            Assert.True(life.Smoke > steady * 2f);
        }

        [Fact]
        public void ATorchLightsFasterThanACampfire()
        {
            var torch = new FireLife(5f);
            life.Step(false, Frame);
            torch.Step(false, Frame);
            for (int i = 0; i < 60; i++)
            {
                life.Step(true, Frame);
                torch.Step(true, Frame);
            }
            Assert.True(torch.Flame > life.Flame * 3f);
        }

        private List<FireStage> Stages(bool lit, float seconds)
        {
            var stages = new List<FireStage>();
            for (float time = 0f; time < seconds; time += Frame)
            {
                life.Step(lit, Frame);
                if (stages.Count == 0 || stages[stages.Count - 1] != life.Stage) stages.Add(life.Stage);
            }
            return stages;
        }
    }
}
