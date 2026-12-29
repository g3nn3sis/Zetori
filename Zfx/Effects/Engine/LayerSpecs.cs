// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Zfx.Effects.Engine.Drawing;

namespace Zetori.Zfx.Effects.Engine
{
    internal static class LayerSpecs
    {
        private const float BurstAnchor = 0.16f;
        private const float BurstPace = 0.588f;
        private const float CrownAnchor = 0.21f;
        private const float CrownPace = 0.87f;
        private const float SplatterPace = 0.741f;

        private static readonly LayerSpec[] Specs = Build();

        internal static int Count => Specs.Length;

        internal static LayerSpec Of(LayerId id) => Specs[(int)id];

        internal static bool Bends(LayerId id) => EffectLooks.Bends(Of(id).Look);

        private static LayerSpec[] Build()
        {
            var specs = new LayerSpec[Enum.GetValues(typeof(LayerId)).Length];
            specs[(int)LayerId.FireGlow] = Light(EffectGroup.Fire, 48, 1f);
            specs[(int)LayerId.FireEmbers] = Embers(EffectGroup.Fire, 260);
            specs[(int)LayerId.FireHaze] = Haze(EffectGroup.Fire);
            specs[(int)LayerId.TaggedGlow] = Light(EffectGroup.TaggedPlayers, 60, 1f);
            specs[(int)LayerId.TaggedSmoke] = Cloud(EffectGroup.TaggedPlayers, 160, 0.55f, 1.8f, -0.03f, 0.6f);
            specs[(int)LayerId.TaggedHaze] = Haze(EffectGroup.TaggedPlayers);
            specs[(int)LayerId.LavaDrops] = Lava(EffectGroup.TaggedPlayers, 120);
            specs[(int)LayerId.LavaEmbers] = Embers(EffectGroup.TaggedPlayers, 220);
            specs[(int)LayerId.StoneChips] = Solid(EffectGroup.TaggedPlayers, EffectLook.Stone, EffectShape.Chunk, 120);
            specs[(int)LayerId.IceShards] = Solid(EffectGroup.TaggedPlayers, EffectLook.Ice, EffectShape.Shard, 140);
            specs[(int)LayerId.TaggedFlakes] = Flakes(EffectGroup.TaggedPlayers, 260);
            specs[(int)LayerId.TagGlow] = Light(EffectGroup.Tags, 12, 1.6f);
            specs[(int)LayerId.TagShock] = new LayerSpec(EffectGroup.Tags, EffectLook.Shock, EffectShape.Facing, 12) { Softness = 0f };
            specs[(int)LayerId.TagFlash] = new LayerSpec(EffectGroup.Tags, EffectLook.Flash, EffectShape.Facing, 12) { Softness = 0.15f, Glow = 1f };
            specs[(int)LayerId.TagSparks] = Sparks(EffectGroup.Tags, 320);
            specs[(int)LayerId.TagSmoke] = Cloud(EffectGroup.Tags, 24, 0.45f, 1.5f, -0.03f, 1.5f);
            specs[(int)LayerId.TapDust] = Burst(EffectGroup.HandTaps, 40);
            specs[(int)LayerId.TapGrit] = Solid(EffectGroup.HandTaps, EffectLook.Stone, EffectShape.Chunk, 160);
            specs[(int)LayerId.SnowPatch] = Patch(EffectGroup.Throwables, EffectLook.SnowPatch, 40);
            specs[(int)LayerId.SnowBurst] = Burst(EffectGroup.Throwables, 24);
            specs[(int)LayerId.SnowClumps] = Solid(EffectGroup.Throwables, EffectLook.Snow, EffectShape.Chunk, 120);
            specs[(int)LayerId.SnowMist] = Cloud(EffectGroup.Throwables, 160, 0.4f, 1.9f, 0.04f, 4.4f);
            specs[(int)LayerId.SnowGrit] = Flakes(EffectGroup.Throwables, 420);
            specs[(int)LayerId.ThrownGlow] = Light(EffectGroup.Throwables, 12, 1.4f);
            specs[(int)LayerId.ThrownPatch] = Patch(EffectGroup.Throwables, EffectLook.LavaPatch, 20);
            specs[(int)LayerId.ThrownLava] = new LayerSpec(EffectGroup.Throwables, EffectLook.Splatter, EffectShape.Facing, 16) { Pace = SplatterPace, Softness = 0.02f };
            specs[(int)LayerId.ThrownEmbers] = Embers(EffectGroup.Throwables, 160);
            specs[(int)LayerId.WetPatch] = Patch(EffectGroup.Throwables, EffectLook.WetPatch, 30);
            specs[(int)LayerId.WaterBurst] = new LayerSpec(EffectGroup.Throwables, EffectLook.Crown, EffectShape.Facing, 16) { Pace = SplatterPace, Softness = 0.02f, Sheet = EffectSheet.Burst };
            specs[(int)LayerId.BurstDrops] = Drops(EffectGroup.Throwables, 120);
            specs[(int)LayerId.WaterCrown] = new LayerSpec(EffectGroup.Water, EffectLook.Crown, EffectShape.Facing, 24) { Softness = 0f, Lift = 0.5f, Pace = CrownPace, Anchor = CrownAnchor };
            specs[(int)LayerId.WaterDrops] = Drops(EffectGroup.Water, 200);
            specs[(int)LayerId.WaterRings] = new LayerSpec(EffectGroup.Water, EffectLook.Ripple, EffectShape.Flat, 48) { Softness = 0f };
            specs[(int)LayerId.SnowPrints] = Patch(EffectGroup.HandTaps, EffectLook.SnowPrint, 260);
            specs[(int)LayerId.RainCrowns] = new LayerSpec(EffectGroup.Weather, EffectLook.Crown, EffectShape.Facing, 90) { Softness = 0f, Lift = 0.5f, Pace = CrownPace, Anchor = CrownAnchor };
            return specs;
        }

        private static LayerSpec Light(EffectGroup group, int most, float strength) =>
            new LayerSpec(group, EffectLook.Glow, EffectShape.Box, most) { FadeIn = 0.5f, FadeOut = 0.5f, Softness = 0f, Strength = strength };

        private static LayerSpec Patch(EffectGroup group, EffectLook look, int most) => new LayerSpec(group, look, EffectShape.Box, most) { Softness = 0f };

        private static LayerSpec Burst(EffectGroup group, int most) =>
            new LayerSpec(group, EffectLook.Burst, EffectShape.Facing, most) { Softness = 0.06f, Pace = BurstPace, Anchor = BurstAnchor, Strength = 0.95f };

        private static LayerSpec Haze(EffectGroup group) =>
            new LayerSpec(group, EffectLook.Haze, EffectShape.Facing, 48) { FadeIn = 0.3f, FadeOut = 0.5f, Softness = 0.2f, StartSize = 0.8f, EndSize = 1.3f };

        private static LayerSpec Cloud(EffectGroup group, int most, float startSize, float endSize, float fall, float drag) =>
            new LayerSpec(group, EffectLook.Puff, EffectShape.Facing, most) { StartSize = startSize, EndSize = endSize, Fall = fall, Drag = drag, FadeIn = 0.12f, FadeOut = 0.35f, Spin = 22f, Softness = 0.22f, Turbulence = 0.06f };

        private static LayerSpec Embers(EffectGroup group, int most) =>
            new LayerSpec(group, EffectLook.Spark, EffectShape.Streaked, most) { Fall = -0.07f, Drag = 0.7f, Turbulence = 0.55f, EndSize = 0.35f, FadeOut = 0.5f, Stretch = 0.03f, Softness = 0.02f, Strength = 1.5f };

        private static LayerSpec Sparks(EffectGroup group, int most) =>
            new LayerSpec(group, EffectLook.Spark, EffectShape.Streaked, most) { Fall = 0.75f, Drag = 1.6f, EndSize = 0.3f, FadeOut = 0.45f, Stretch = 0.04f, Softness = 0.02f, Strength = 1.7f };

        private static LayerSpec Lava(EffectGroup group, int most) =>
            new LayerSpec(group, EffectLook.Molten, EffectShape.Chunk, most) { Fall = 0.85f, Drag = 0.3f, EndSize = 0.25f, FadeOut = 0.7f, Spin = 160f, Strength = 26f };

        private static LayerSpec Solid(EffectGroup group, EffectLook look, EffectShape shape, int most) =>
            new LayerSpec(group, look, shape, most) { Fall = 1f, Drag = 0.25f, EndSize = 0.15f, FadeOut = 0.72f, Spin = 420f, Strength = 22f };

        private static LayerSpec Flakes(EffectGroup group, int most) =>
            new LayerSpec(group, EffectLook.Flake, EffectShape.Facing, most) { Fall = 0.22f, Drag = 2.2f, Turbulence = 0.3f, EndSize = 0.6f, FadeOut = 0.6f, Spin = 90f, Softness = 0.02f };

        private static LayerSpec Drops(EffectGroup group, int most) =>
            new LayerSpec(group, EffectLook.Droplet, EffectShape.Streaked, most) { Fall = 1f, Drag = 0.15f, EndSize = 0.55f, FadeOut = 0.8f, Stretch = 0.02f, Softness = 0.02f };
    }
}
