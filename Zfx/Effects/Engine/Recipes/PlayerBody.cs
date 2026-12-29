// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal static class PlayerBody
    {
        private const float Radius = 0.27f;
        private const float Low = -0.3f;
        private const float High = 0.28f;

        internal static Vector3 Surface(in EffectCue cue) =>
            cue.Place + (EffectDice.Ring() * Radius * EffectDice.Between(0.75f, 1f) + new Vector3(0f, EffectDice.Between(Low, High), 0f)) * cue.Scale;
    }
}
