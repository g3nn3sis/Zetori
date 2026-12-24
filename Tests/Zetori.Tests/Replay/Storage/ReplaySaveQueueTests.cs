// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Storage;

namespace Zetori.Tests.Replay.Storage
{
    [Collection(BackgroundSaveCollection.Name)]
    public sealed class ReplaySaveQueueTests
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

        [Fact]
        public void EnqueueReturnsTheReservedName()
        {
            var queue = new ReplaySaveQueue(name => name == "Taken");
            var written = new List<string>();

            string first = queue.Enqueue("Taken", written.Add);
            string second = queue.Enqueue("Taken", written.Add);

            Assert.True(queue.Wait(Timeout));
            Assert.Equal(new[] { first, second }, written);
            Assert.DoesNotContain("Taken", written);
            Assert.NotEqual(first, second);
        }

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
            Assert.True(queue.TryTake(out string first, out Exception? error, out _));
            Assert.Equal("Clip", first);
            Assert.Same(failure, error);
            Assert.False(queue.Contains("CLIP"));
            Assert.True(queue.IsSaving);
            Assert.True(queue.TryTake(out string second, out error, out _));
            Assert.Equal("clip (2)", second);
            Assert.Null(error);
            Assert.False(queue.TryTake(out _, out _, out _));
            Assert.False(queue.IsSaving);
        }

        [Fact]
        public void ImportSharesReservationsWithSavesAndReleasesOnFailure()
        {
            var queue = new ReplaySaveQueue(name => name == "Run");
            queue.Enqueue("Run", _ => { });
            Assert.Throws<IOException>(() => queue.Import("Run", name =>
            {
                Assert.Equal("Run (3)", name);
                queue.Enqueue("Run", _ => { });
                Assert.True(queue.Contains("run (4)"));
                throw new IOException();
            }));
            Assert.False(queue.Contains("Run (3)"));
            Assert.Equal("Run (3)", queue.Import("Run", _ => { }));
            Assert.False(queue.Contains("Run (3)"));
            Assert.True(queue.Wait(Timeout));
        }

        [Fact]
        public void CameraFailurePreservesClipAndFailedClipSkipsCameraWrite()
        {
            var queue = new ReplaySaveQueue(_ => false);
            var failure = new IOException();
            int cameraWrites = 0;
            queue.Enqueue("First", _ => { }, _ =>
            {
                cameraWrites++;
                throw failure;
            });
            queue.Enqueue("Second", _ => throw failure, _ => cameraWrites++);
            Assert.True(queue.Wait(Timeout));
            Assert.Equal(1, cameraWrites);
            Assert.True(queue.TryTake(out _, out Exception? error, out Exception? cameraError));
            Assert.Null(error);
            Assert.Same(failure, cameraError);
            Assert.True(queue.TryTake(out _, out error, out cameraError));
            Assert.Same(failure, error);
            Assert.Null(cameraError);
        }

        [Fact]
        public void WaitingOutlastsItsPatienceWhileTheSaveMakesProgress()
        {
            var queue = new ReplaySaveQueue(_ => false);
            TimeSpan patience = TimeSpan.FromSeconds(1);
            queue.Enqueue("Long", _ =>
            {
                for (int step = 0; step < 30; step++)
                {
                    Thread.Sleep(100);
                    queue.ReportProgress();
                }
            });
            Assert.True(queue.Wait(patience));
        }

        [Fact]
        public void WaitingGivesUpOnceTheSaveStalls()
        {
            var queue = new ReplaySaveQueue(_ => false);
            using var started = new ManualResetEventSlim();
            using var resume = new ManualResetEventSlim();
            queue.Enqueue("Stuck", _ =>
            {
                started.Set();
                resume.Wait(Timeout);
            });
            try
            {
                Assert.True(started.Wait(Timeout));
                Assert.False(queue.Wait(TimeSpan.FromMilliseconds(50)));
            }
            finally
            {
                resume.Set();
                Assert.True(queue.Wait(Timeout));
            }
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
                Assert.False(queue.TryTake(out _, out _, out _));
            }
            finally
            {
                resume.Set();
                Assert.True(queue.Wait(Timeout));
            }
            Assert.True(queue.TryTake(out string first, out _, out _));
            Assert.Equal("Run (2)", first);
            Assert.False(queue.Contains(first));
            Assert.True(queue.Contains("Run (3)"));
        }
    }
}
