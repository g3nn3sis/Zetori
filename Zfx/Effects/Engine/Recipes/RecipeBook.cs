// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal static class RecipeBook
    {
        internal static IRecipe For(StandIn part) => part switch
        {
            StandIn.Flames => new FireRecipe(false),
            StandIn.LavaPlayer => new LavaPlayerRecipe(),
            StandIn.StonePlayer => new StonePlayerRecipe(),
            StandIn.IcePlayer => new IcePlayerRecipe(),
            StandIn.SnowPlayer => new SnowPlayerRecipe(),
            StandIn.SnowHit => new SnowHitRecipe(),
            StandIn.LavaHit => new LavaHitRecipe(),
            StandIn.WaterHit => new WaterHitRecipe(),
            StandIn.BigSplash => new SplashRecipe(true),
            StandIn.SmallSplash => new SplashRecipe(false),
            StandIn.TagSparks => new TagRecipe(),
            StandIn.TapDust => new TapRecipe(),
            _ => throw new ArgumentOutOfRangeException(nameof(part), part, null)
        };
    }
}
