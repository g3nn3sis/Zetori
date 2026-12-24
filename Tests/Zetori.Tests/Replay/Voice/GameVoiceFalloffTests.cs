// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Voice;

namespace Zetori.Tests.Replay.Voice
{
    public sealed class GameVoiceFalloffTests
    {
        private static readonly (float Time, float Value, float InSlope, float OutSlope)[] Keys = GameVoiceFalloff.Keys();

        [Fact]
        public void TheCurveIsKeyedAsAShareOfTheFarDistance()
        {
            Assert.Equal(GameVoiceFalloff.Distances.Length, Keys.Length);
            for (int i = 0; i < Keys.Length; i++)
            {
                Assert.Equal(GameVoiceFalloff.Distances[i] / GameVoiceFalloff.MaxDistance, Keys[i].Time, 6);
                Assert.Equal(GameVoiceFalloff.Gains[i], Keys[i].Value);
            }
        }

        [Fact]
        public void NeighbouringKeysShareASlopeSoTheCurveRunsStraightBetweenThem()
        {
            for (int i = 1; i < Keys.Length; i++)
            {
                float slope = (Keys[i].Value - Keys[i - 1].Value) / (Keys[i].Time - Keys[i - 1].Time);

                Assert.Equal(slope, Keys[i - 1].OutSlope, 3);
                Assert.Equal(slope, Keys[i].InSlope, 3);
            }
        }

        [Fact]
        public void TheCurveIsLevelBeforeTheFirstKeyAndAfterTheLast()
        {
            Assert.Equal(0f, Keys[0].InSlope);
            Assert.Equal(0f, Keys[Keys.Length - 1].OutSlope);
        }
    }
}
