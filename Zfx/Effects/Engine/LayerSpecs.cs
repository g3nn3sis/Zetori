// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Zfx.Effects.Engine.Drawing;

namespace Zetori.Zfx.Effects.Engine
{
    internal static class LayerSpecs
    {
        private static readonly LayerSpec[] Specs = Build();

        internal static int Count => Specs.Length;

        internal static LayerSpec Of(LayerId id) => Specs[(int)id];

        internal static bool Bends(LayerId id) => EffectLooks.Bends(Of(id).Look);

        private static LayerSpec[] Build()
        {
            var specs = new LayerSpec[Enum.GetValues(typeof(LayerId)).Length];
            specs[(int)LayerId.FireGlow] = Light(EffectGroup.Fire, 48, 1f);
            specs[(int)LayerId.FireSmoke] = Cloud(EffectGroup.Fire, 120, 0.45f, 2.2f, -0.02f, 0.4f);
            specs[(int)LayerId.Flames] = new LayerSpec(EffectGroup.Fire, EffectLook.Flame, EffectShape.Upright, 160) { FadeIn = 0.22f, FadeOut = 0.68f, Softness = 0.08f, StartSize = 0.94f, EndSize = 1.04f, Strength = 0.75f };
            specs[(int)LayerId.FireEmbers] = Embers(EffectGroup.Fire, 220);
            specs[(int)LayerId.FireHaze] = new LayerSpec(EffectGroup.Fire, EffectLook.Haze, EffectShape.Facing, 48) { FadeIn = 0.3f, FadeOut = 0.5f, Softness = 0.2f, StartSize = 0.7f, EndSize = 1.4f };
            specs[(int)LayerId.TaggedGlow] = Light(EffectGroup.TaggedPlayers, 40, 1f);
            specs[(int)LayerId.TaggedSmoke] = Cloud(EffectGroup.TaggedPlayers, 160, 0.5f, 1.9f, -0.03f, 0.3f);
            specs[(int)LayerId.LavaDrops] = Lava(EffectGroup.TaggedPlayers, 180);
            specs[(int)LayerId.LavaEmbers] = Embers(EffectGroup.TaggedPlayers, 220);
            specs[(int)LayerId.StoneChips] = Solid(EffectGroup.TaggedPlayers, EffectLook.Stone, EffectShape.Chunk, 120);
            specs[(int)LayerId.IceShards] = Solid(EffectGroup.TaggedPlayers, EffectLook.Ice, EffectShape.Shard, 140);
            specs[(int)LayerId.TaggedFlakes] = Flakes(EffectGroup.TaggedPlayers, 260);
            specs[(int)LayerId.TagGlow] = Light(EffectGroup.Tags, 12, 1.6f);
            specs[(int)LayerId.TagSparks] = Sparks(EffectGroup.Tags, 320);
            specs[(int)LayerId.TagSmoke] = Cloud(EffectGroup.Tags, 40, 0.5f, 1.8f, -0.02f, 1.5f);
            specs[(int)LayerId.TapDust] = Cloud(EffectGroup.HandTaps, 140, 0.4f, 1.7f, 0.01f, 3f);
            specs[(int)LayerId.TapGrit] = Solid(EffectGroup.HandTaps, EffectLook.Stone, EffectShape.Chunk, 160);
            specs[(int)LayerId.SnowMist] = Cloud(EffectGroup.Throwables, 160, 0.4f, 1.9f, 0.04f, 4.4f);
            specs[(int)LayerId.SnowClumps] = Solid(EffectGroup.Throwables, EffectLook.Snow, EffectShape.Chunk, 220);
            specs[(int)LayerId.SnowGrit] = Flakes(EffectGroup.Throwables, 420);
            specs[(int)LayerId.ThrownGlow] = Light(EffectGroup.Throwables, 12, 1.4f);
            specs[(int)LayerId.ThrownLava] = Lava(EffectGroup.Throwables, 100);
            specs[(int)LayerId.ThrownEmbers] = Embers(EffectGroup.Throwables, 160);
            specs[(int)LayerId.BurstDrops] = Drops(EffectGroup.Throwables, 200);
            specs[(int)LayerId.BurstMist] = Cloud(EffectGroup.Throwables, 40, 0.5f, 1.7f, 0.05f, 3f);
            specs[(int)LayerId.WaterMist] = Cloud(EffectGroup.Water, 80, 0.5f, 1.8f, 0.05f, 2.6f);
            specs[(int)LayerId.WaterCrown] = new LayerSpec(EffectGroup.Water, EffectLook.Crown, EffectShape.Upright, 24) { Softness = 0f, Lift = 0.5f };
            specs[(int)LayerId.WaterDrops] = Drops(EffectGroup.Water, 320);
            specs[(int)LayerId.WaterRings] = new LayerSpec(EffectGroup.Water, EffectLook.Ripple, EffectShape.Flat, 48) { Softness = 0f };
            return specs;
        }

        private static LayerSpec Light(EffectGroup group, int most, float strength) =>
            new LayerSpec(group, EffectLook.Glow, EffectShape.Box, most) { FadeIn = 0.5f, FadeOut = 0.5f, Softness = 0f, Strength = strength };

        private static LayerSpec Cloud(EffectGroup group, int most, float startSize, float endSize, float fall, float drag) =>
            new LayerSpec(group, EffectLook.Puff, EffectShape.Facing, most) { StartSize = startSize, EndSize = endSize, Fall = fall, Drag = drag, FadeIn = 0.06f, FadeOut = 0.35f, Spin = 22f, Softness = 0.22f, Turbulence = 0.06f };

        private static LayerSpec Embers(EffectGroup group, int most) =>
            new LayerSpec(group, EffectLook.Spark, EffectShape.Streaked, most) { Fall = -0.07f, Drag = 0.7f, Turbulence = 0.55f, EndSize = 0.35f, FadeOut = 0.5f, Stretch = 0.035f, Softness = 0.02f, Strength = 1.3f };

        private static LayerSpec Sparks(EffectGroup group, int most) =>
            new LayerSpec(group, EffectLook.Spark, EffectShape.Streaked, most) { Fall = 0.75f, Drag = 1.6f, EndSize = 0.3f, FadeOut = 0.45f, Stretch = 0.045f, Softness = 0.02f, Strength = 1.7f };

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
