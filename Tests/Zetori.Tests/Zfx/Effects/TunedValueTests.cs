// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects;

namespace Zetori.Tests.Zfx.Effects
{
    public sealed class TunedValueTests
    {
        private readonly TunedValue<float> value = new TunedValue<float>((a, b) => a == b);
        private float game = 10f;

        [Fact]
        public void AdjustingAgainStartsFromTheGamesValue()
        {
            Scale(2f);
            Scale(2f);
            Assert.Equal(20f, game);
            Scale(3f);
            Assert.Equal(30f, game);
        }

        [Fact]
        public void ResettingBringsTheGamesValueBack()
        {
            Scale(2f);
            Scale(1f);
            Assert.Equal(10f, game);
        }

        [Fact]
        public void AValueTheGameSetsLaterIsTheNewStartingPoint()
        {
            Scale(2f);
            game = 4f;
            Scale(2f);
            Assert.Equal(8f, game);
            Scale(1f);
            Assert.Equal(4f, game);
        }

        [Fact]
        public void AValueTheGameSetsWhileNothingIsAdjustedIsKept()
        {
            Scale(1f);
            game = 6f;
            Scale(0.5f);
            Assert.Equal(3f, game);
        }

        [Fact]
        public void WhatUnityStoresCountsAsWritten()
        {
            float wanted = value.Original(game) * 2f;
            Assert.True(value.NeedsWrite(game, wanted));
            game = 19.9f;
            value.Keep(game);
            Assert.Equal(10f, value.Original(game));
        }

        [Fact]
        public void AnObjectTheGameKeepsUsingIsCopied()
        {
            var shared = new[] { 1f };
            var tuned = new TunedValue<float[]>((a, b) => a.SequenceEqual(b), colors => (float[])colors.Clone());
            float[] wanted = tuned.Original(shared).Select(color => color * 2f).ToArray();
            Assert.True(tuned.NeedsWrite(shared, wanted));
            wanted.CopyTo(shared, 0);
            tuned.Keep(shared);
            Assert.Equal(new[] { 1f }, tuned.Original(shared));
        }

        private void Scale(float factor)
        {
            float wanted = value.Original(game) * factor;
            if (!value.NeedsWrite(game, wanted)) return;
            game = wanted;
            value.Keep(game);
        }
    }
}
