// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Sky;
using Zetori.UI.InGame.Companions.Scenes;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Tests.UI.InGame.Companions.Scenes
{
    public sealed class LookSceneTests
    {
        private const int PaletteSize = 512;

        private static RecordingBrush Drawn(ZfxLook look, SkyScene sky, bool paintSky = true, float time = 3f)
        {
            var brush = new RecordingBrush();
            new LookScene(brush).Draw(look, sky, paintSky, time);
            return brush;
        }

        private static float Brightness(RecordingBrush brush) => brush.Shapes.Average(shape => shape.Color.R + shape.Color.G + shape.Color.B);

        [Fact]
        public void EveryPresetFitsThePaletteAndTheWindow()
        {
            foreach (ZfxPreset preset in ZfxPresets.All)
            {
                for (float time = 0f; time < 90f; time += 7.3f)
                {
                    RecordingBrush brush = Drawn(preset.Look, preset.Sky ?? SkyScene.At(14.5f, 1f), true, time);
                    Assert.InRange(brush.Shapes.Count, 20, PaletteSize);
                    Assert.All(brush.Shapes, shape =>
                    {
                        Assert.InRange(shape.X, -1.05f, 1.05f);
                        Assert.InRange(shape.Depth, 0f, 1f);
                        Assert.InRange(shape.Color.R, 0f, 1f);
                        Assert.InRange(shape.Color.G, 0f, 1f);
                        Assert.InRange(shape.Color.B, 0f, 1f);
                    });
                }
            }
        }

        [Fact]
        public void NightIsDarkerThanNoon()
        {
            var look = new ZfxLook();
            Assert.True(Brightness(Drawn(look, SkyScene.At(23f, 1f))) < Brightness(Drawn(look, SkyScene.At(12f, 1f))) * 0.7f);
        }

        [Fact]
        public void PuddlesAndMistFollowTheirSliders()
        {
            var dry = new ZfxLook { [ZfxControl.Puddles] = 0f, [ZfxControl.Fog] = 0f };
            var wet = new ZfxLook { [ZfxControl.Puddles] = 1f, [ZfxControl.Fog] = 0.5f };
            SkyScene noon = SkyScene.At(12f, 1f);
            Assert.True(Drawn(wet, noon).Shapes.Count >= Drawn(dry, noon).Shapes.Count + 8);
        }

        [Fact]
        public void APictureOfTheSkyReplacesThePaintedOne()
        {
            var look = new ZfxLook();
            SkyScene noon = SkyScene.At(12f, 1f);
            Assert.True(Drawn(look, noon, false).Shapes.Count < Drawn(look, noon).Shapes.Count);
        }
    }
}
