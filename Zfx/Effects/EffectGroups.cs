// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects
{
    internal static class EffectGroups
    {
        private static readonly EffectGroupInfo[] Infos =
        {
            new EffectGroupInfo(EffectGroup.Fire, "Fire", "Fire", "Campfires, fireplaces and torches.", (0.25f, 0.55f, 1f)),
            new EffectGroupInfo(EffectGroup.TaggedPlayers, "Tagged Players", "Tagged Players", "The lava, rock, ice and snow that comes off tagged players.", (1f, 0.2f, 0.7f)),
            new EffectGroupInfo(EffectGroup.Tags, "Tags", "Tags & High Fives", "The burst when someone is tagged, high fives or fist bumps.", (1f, 0.8f, 0.2f)),
            new EffectGroupInfo(EffectGroup.HandTaps, "Hand Taps", "Hand Taps", "Dust and other effects where hands hit a surface.", (0.6f, 0.9f, 1f)),
            new EffectGroupInfo(EffectGroup.Cosmetics, "Cosmetics", "Cosmetics", "Particles and trails from what players wear and hold.", (0.7f, 0.4f, 1f)),
            new EffectGroupInfo(EffectGroup.Throwables, "Throwables", "Throwables", "Trails and hits from snowballs, slingshots and other thrown things.", (0.4f, 1f, 0.6f)),
            new EffectGroupInfo(EffectGroup.Water, "Water", "Water", "Splashes, ripples, bubbles and drips.", (0.3f, 0.8f, 1f)),
            new EffectGroupInfo(EffectGroup.Weather, "Weather", "Weather", "Rain, falling snow, leaves and blossom.", (0.7f, 0.8f, 1f)),
            new EffectGroupInfo(EffectGroup.Map, "Map", "Map & Everything Else", "The volcano, fireworks, smoke and every effect not in another group.", (1f, 0.6f, 0.3f))
        };

        internal static IReadOnlyList<EffectGroupInfo> All => Infos;

        internal static int Count => Infos.Length;

        internal static EffectGroupInfo Of(EffectGroup group) => Infos[(int)group];
    }
}
