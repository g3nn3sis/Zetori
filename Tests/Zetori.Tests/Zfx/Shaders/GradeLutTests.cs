// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Shaders.Grading;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Tests.Zfx.Shaders
{
    public sealed class GradeLutTests
    {
        private static ZfxLook Plain()
        {
            var look = new ZfxLook();
            foreach (ZfxControlInfo info in ZfxControls.All)
                if (info.Group is ZfxGroup.Color or ZfxGroup.Tones && info.Control is not (ZfxControl.ShadowHue or ZfxControl.HighlightHue)) look[info.Control] = 0f;
            return look;
        }

        private static byte[] Bake(ZfxLook look)
        {
            var texels = new byte[GradeLut.ByteCount];
            GradeLut.Bake(look, texels);
            return texels;
        }

        private static (int R, int G, int B) At(byte[] texels, int r, int g, int b)
        {
            int index = (g * GradeLut.Width + b * GradeLut.Size + r) * GradeLut.BytesPerTexel;
            return (texels[index], texels[index + 1], texels[index + 2]);
        }

        [Fact]
        public void PlainLookLeavesColoursAlone()
        {
            byte[] texels = Bake(Plain());
            for (int step = 0; step < GradeLut.Size; step += 5)
            {
                int expected = (int)Math.Round(step * 255.0 / (GradeLut.Size - 1));
                (int r, int g, int b) = At(texels, step, 31 - step, step / 2);
                Assert.InRange(r, expected - 1, expected + 1);
                Assert.InRange(g, 255 - expected - 2, 255 - expected + 2);
                Assert.InRange(b, (int)(step / 2 * 255.0 / 31) - 1, (int)(step / 2 * 255.0 / 31) + 2);
            }
        }

        [Fact]
        public void NoSaturationMakesGrey()
        {
            ZfxLook look = Plain();
            look[ZfxControl.Saturation] = -1f;
            (int r, int g, int b) = At(Bake(look), 28, 9, 3);
            Assert.InRange(Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)), 0, 1);
        }

        [Fact]
        public void ExposureAndTemperatureMoveTheRightWay()
        {
            ZfxLook brighter = Plain();
            brighter[ZfxControl.Exposure] = 1f;
            ZfxLook warmer = Plain();
            warmer[ZfxControl.Temperature] = 1f;
            var plain = At(Bake(Plain()), 14, 14, 14);
            Assert.True(At(Bake(brighter), 14, 14, 14).G > plain.G);
            var warm = At(Bake(warmer), 14, 14, 14);
            Assert.True(warm.R > plain.R);
            Assert.True(warm.B < plain.B);
        }

        [Fact]
        public void FilmicCurveKeepsPlayerColoursRecognisable()
        {
            ZfxLook look = Plain();
            look[ZfxControl.Filmic] = 1f;
            (int r, int g, int b) = At(Bake(look), 30, 14, 2);
            Assert.True(r > g + 60, $"Orange turned yellow: {r}, {g}, {b}");
            Assert.True(g > b);
        }

        [Fact]
        public void EveryPresetKeepsGreysInOrder()
        {
            foreach (ZfxPreset preset in ZfxPresets.All)
            {
                byte[] texels = Bake(preset.Look);
                int previous = -1;
                for (int step = 0; step < GradeLut.Size; step++)
                {
                    int green = At(texels, step, step, step).G;
                    Assert.True(green >= previous, $"{preset.Name} folds back at {step}");
                    previous = green;
                }
            }
        }

        [Fact]
        public void RejectsTheWrongTableSize() => Assert.Throws<ArgumentException>(() => GradeLut.Bake(new ZfxLook(), new byte[4]));
    }
}
