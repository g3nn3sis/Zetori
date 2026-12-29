// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects.Engine;

namespace Zetori.Tests.Zfx.Effects.Engine
{
    public sealed class LayerSpecsTests
    {
        private const int MostParticles = 4500;

        [Fact]
        public void EveryLayerIsDescribed() => Assert.All(Enum.GetValues(typeof(LayerId)).Cast<LayerId>(), id => Assert.NotNull(LayerSpecs.Of(id)));

        [Fact]
        public void ParticlesHaveACeiling() => Assert.InRange(Enum.GetValues(typeof(LayerId)).Cast<LayerId>().Sum(id => LayerSpecs.Of(id).Most), 1, MostParticles);
    }
}
