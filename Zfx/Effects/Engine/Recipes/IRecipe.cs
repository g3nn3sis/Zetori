// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal interface IRecipe
    {
        void Run(EffectScene scene, in EffectCue cue, float deltaTime);
    }
}
