// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.InGame.Companions.Scenes;
using Zetori.Zfx.Effects;

namespace Zetori.Tests.UI.InGame.Companions.Scenes
{
    public sealed class EffectSceneTests
    {
        private const int PaletteSize = 512;

        private static readonly EffectGroup[] Groups = (EffectGroup[])Enum.GetValues(typeof(EffectGroup));

        private static int ShapesOver(EffectGroup group, EffectTuning tuning)
        {
            var brush = new RecordingBrush();
            var scene = new EffectScene(brush);
            for (int i = 0; i < 40; i++) scene.Draw(group, tuning, 0.05f);
            return brush.Shapes.Count;
        }

        [Fact]
        public void EveryGroupStaysInsideItsWindowAtTheLargestSettings()
        {
            var largest = new EffectTuning(true, 3f, 3f, 3f, 3f, (1f, 0f, 1f));
            foreach (EffectGroup group in Groups)
            {
                var scene = new EffectScene(new RecordingBrush());
                for (int i = 0; i < 60; i++)
                {
                    var brush = new RecordingBrush();
                    scene = new EffectScene(brush);
                    scene.Draw(group, largest, i * 0.07f);
                    Assert.InRange(brush.Shapes.Count, 1, PaletteSize);
                    Assert.All(brush.Shapes, shape =>
                    {
                        Assert.InRange(shape.X, -1f, 1f);
                        Assert.InRange(shape.Y, -EffectScene.HalfHeight, EffectScene.HalfHeight);
                        Assert.InRange(shape.Depth, 0f, 1f);
                    });
                }
            }
        }

        [Fact]
        public void HidingAGroupLeavesOnlyTheScenery()
        {
            var hidden = new EffectTuning(false, 1f, 1f, 1f, 1f, null);
            foreach (EffectGroup group in Groups) Assert.True(ShapesOver(group, hidden) < ShapesOver(group, EffectTuning.Plain));
        }

        [Fact]
        public void AmountAddsParticles()
        {
            var plenty = new EffectTuning(true, 2.5f, 1f, 1f, 1f, null);
            foreach (EffectGroup group in Groups) Assert.True(ShapesOver(group, plenty) > ShapesOver(group, EffectTuning.Plain));
        }

        [Fact]
        public void OwnColorIsUsed()
        {
            var brush = new RecordingBrush();
            new EffectScene(brush).Draw(EffectGroup.Weather, new EffectTuning(true, 1f, 1f, 1f, 1f, (0f, 1f, 0f)), 0.5f);
            Assert.Contains(brush.Shapes, shape => shape.Color.G > 0.99f && shape.Color.R < 0.01f && shape.Color.B < 0.01f);
        }
    }
}
