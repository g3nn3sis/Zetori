// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Storage;

namespace Zetori.Tests.Replay.Storage
{
    public sealed class ReplaySaveQueueTests
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

        [Fact]
        public void FailedWriteYieldsItsOwnResultAndDoesNotCancelTheNextSave()
        {
            var queue = new ReplaySaveQueue(_ => false);
            var written = new List<string>();
            var failure = new IOException();
            queue.Enqueue("Clip", name =>
            {
                written.Add(name);
                throw failure;
            });
            queue.Enqueue("clip", written.Add);
            Assert.True(queue.Wait(Timeout));
            Assert.Equal(new[] { "Clip", "clip (2)" }, written);
            Assert.True(queue.TryTake(out string first, out Exception? error));
            Assert.Equal("Clip", first);
            Assert.Same(failure, error);
            Assert.False(queue.Contains("CLIP"));
            Assert.True(queue.IsSaving);
            Assert.True(queue.TryTake(out string second, out error));
            Assert.Equal("clip (2)", second);
            Assert.Null(error);
            Assert.False(queue.TryTake(out _, out _));
            Assert.False(queue.IsSaving);
        }

        [Fact]
        public void ReservesDiskAndQueueNamesUntilResultsAreCollected()
        {
            var queue = new ReplaySaveQueue(name => name == "Run");
            using var resume = new ManualResetEventSlim();
            queue.Enqueue("Run", _ => resume.Wait(Timeout));
            queue.Enqueue("Run", _ => { });
            try
            {
                Assert.True(queue.Contains("run (2)"));
                Assert.True(queue.Contains("Run (3)"));
                Assert.False(queue.Wait(TimeSpan.Zero));
                Assert.False(queue.TryTake(out _, out _));
            }
            finally
            {
                resume.Set();
                Assert.True(queue.Wait(Timeout));
            }
            Assert.True(queue.TryTake(out string first, out _));
            Assert.Equal("Run (2)", first);
            Assert.False(queue.Contains(first));
            Assert.True(queue.Contains("Run (3)"));
        }
    }
}
