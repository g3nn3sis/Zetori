// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine.Glows;
using Zetori.Zfx.Shaders.Lamps;

namespace Zetori.Zfx.Effects.Engine.Drawing
{
    internal sealed class EffectLamps
    {
        private const int Most = 8;

        private static readonly int Places = Shader.PropertyToID("_ZfxEffectLamps");
        private static readonly int Colors = Shader.PropertyToID("_ZfxEffectLampColors");
        private static readonly int Count = Shader.PropertyToID("_ZfxEffectLampCount");

        private readonly LampBoard nearest = new LampBoard(Most);

        internal void Apply(EffectGlows own, LampBoard? map, Vector3 viewer)
        {
            nearest.Clear();
            if (map != null) OfferMap(map, viewer);
            else OfferOwn(own, viewer);
            Shader.SetGlobalVectorArray(Places, nearest.Places);
            Shader.SetGlobalVectorArray(Colors, nearest.Colors);
            Shader.SetGlobalFloat(Count, nearest.Count);
        }

        private void OfferMap(LampBoard map, Vector3 viewer)
        {
            for (int i = 0; i < map.Count; i++)
            {
                Vector4 place = map.Places[i];
                Vector4 color = map.Colors[i];
                nearest.Offer(new Lamp(place, place.w, color, color.w), viewer);
            }
        }

        private void OfferOwn(EffectGlows own, Vector3 viewer)
        {
            for (int i = 0; i < own.Count; i++)
            {
                EffectGlow glow = own[i];
                nearest.Offer(new Lamp(glow.Place, glow.Range, glow.Color, glow.Size), viewer);
            }
        }
    }
}
