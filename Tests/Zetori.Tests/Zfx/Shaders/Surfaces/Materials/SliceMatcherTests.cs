// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Shaders.Surfaces.Materials;

namespace Zetori.Tests.Zfx.Shaders.Surfaces.Materials
{
    public sealed class SliceMatcherTests
    {
        private static readonly byte[] Bark = Enumerable.Range(0, SlicePrint.Bytes).Select(index => (byte)(index % 200)).ToArray();

        private readonly SurfaceCatalogue catalogue = SurfaceCatalogue.Parse($"bark\tBark\t1\t{new SlicePrint(Bark, 0).Serialize()}");
        private readonly SliceMatcher matcher = new SliceMatcher(5);

        [Fact]
        public void NothingIsMatchedBeforeThePrintsArrive()
        {
            Assert.Equal(0, matcher.Match(catalogue, 10));
            Assert.False(matcher.IsFinished);
        }

        [Fact]
        public void PrintsThatArrivedEarlyWaitForTheirTurn()
        {
            matcher.Receive(Enumerable.Repeat(Bark, 5).SelectMany(print => print).ToArray());
            Assert.Equal(0, matcher.Match(catalogue, 0));
            Assert.Equal(2, matcher.Match(catalogue, 2));
            Assert.False(matcher.IsFinished);
            Assert.Equal(3, matcher.Match(catalogue, 10));
            Assert.True(matcher.IsFinished);
            Assert.All(matcher.Slices, entry => Assert.Equal(SurfaceKind.Bark, entry!.Kind));
        }

        [Fact]
        public void AFailedReadIsKnownAsFailed()
        {
            matcher.Fail();
            Assert.True(matcher.HasFailed);
            Assert.False(matcher.IsFinished);
            Assert.Equal(0, matcher.Match(catalogue, 10));
        }

        [Fact]
        public void TooFewBytesCountAsFailed()
        {
            matcher.Receive(new byte[SlicePrint.Bytes]);
            Assert.True(matcher.HasFailed);
        }
    }
}
