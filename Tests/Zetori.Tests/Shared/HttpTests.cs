// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Shared;

namespace Zetori.Tests.Shared
{
    public sealed class HttpTests
    {
        [Fact]
        public void ReportsCompletionForAnExactDownload()
        {
            using var source = new MemoryStream(new byte[] { 4, 5, 6 });
            using var target = new MemoryStream();
            int percent = 0;

            Http.CopyDownload(source, target, 3, default, value => percent = value);

            Assert.Equal(100, percent);
            Assert.Equal(source.ToArray(), target.ToArray());
        }

        [Fact]
        public void RefusesShortAndOversizedDownloads()
        {
            using var source = new MemoryStream(new byte[4]);
            using var target = new MemoryStream();

            Assert.Throws<InvalidDataException>(() => Http.CopyDownload(source, target, 3, default, null));
            Assert.Equal(0, target.Length);
            source.Position = 0;
            Assert.Throws<EndOfStreamException>(() => Http.CopyDownload(source, target, 5, default, null));
        }

        [Fact]
        public void StopsReadingWhenCancelled()
        {
            using var source = new MemoryStream(new byte[200000]);
            using var cancellation = new CancellationTokenSource();

            Assert.Throws<OperationCanceledException>(() =>
                Http.CopyDownload(source, Stream.Null, source.Length, cancellation.Token, _ => cancellation.Cancel()));
            Assert.True(source.Position < source.Length);
        }
    }
}
