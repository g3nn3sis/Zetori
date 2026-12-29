// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine
{
    internal readonly struct EffectCue
    {
        internal readonly Vector3 Place;
        internal readonly Vector3 Normal;
        internal readonly float Scale;
        internal readonly float Amount;
        internal readonly Color Color;
        internal readonly float Growth;

        internal EffectCue(Vector3 place, Vector3 normal, float scale, float amount, Color color, float growth = 1f)
        {
            Place = place;
            Normal = normal;
            Scale = scale;
            Amount = amount;
            Color = color;
            Growth = growth;
        }

        internal EffectCue Seen(float distance) => new EffectCue(Place, Normal, Scale, Amount, Color, EffectGrowth.At(distance));
    }
}
