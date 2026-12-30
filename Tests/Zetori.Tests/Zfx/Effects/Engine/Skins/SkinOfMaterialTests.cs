// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects.Engine.Skins;

namespace Zetori.Tests.Zfx.Effects.Engine.Skins
{
    public sealed class SkinOfMaterialTests
    {
        [Theory]
        [InlineData(0, (int)TaggedSkin.None)]
        [InlineData(1, (int)TaggedSkin.Stone)]
        [InlineData(2, (int)TaggedSkin.Molten)]
        [InlineData(3, (int)TaggedSkin.Ice)]
        [InlineData(4, (int)TaggedSkin.None)]
        [InlineData(13, (int)TaggedSkin.None)]
        [InlineData(14, (int)TaggedSkin.Ice)]
        [InlineData(-1, (int)TaggedSkin.None)]
        public void EachTagMaterialHasItsSurfaceAndOthersKeepTheirLook(int material, int skin) => Assert.Equal((TaggedSkin)skin, SkinOfMaterial.At(material));
    }
}
