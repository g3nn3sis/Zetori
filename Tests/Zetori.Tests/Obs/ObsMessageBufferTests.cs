// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsMessageBufferTests
    {
        [Fact]
        public void JoinsFragmentsThatSplitACharacter()
        {
            var buffer = new ObsMessageBuffer(64);
            byte[] bytes = Encoding.UTF8.GetBytes("sc\u00e8ne");

            Assert.True(buffer.TryAppend(bytes, 3));
            Assert.True(buffer.TryAppend(bytes.Skip(3).ToArray(), bytes.Length - 3));

            Assert.Equal("sc\u00e8ne", buffer.Take());
            Assert.Equal(string.Empty, buffer.Take());
        }

        [Fact]
        public void RefusesToGrowPastItsLimit()
        {
            var buffer = new ObsMessageBuffer(4);

            Assert.True(buffer.TryAppend(new byte[4], 4));
            Assert.False(buffer.TryAppend(new byte[1], 1));
        }
    }
}
