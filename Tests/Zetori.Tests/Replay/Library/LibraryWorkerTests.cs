// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Library;

namespace Zetori.Tests.Replay.Library
{
    public sealed class LibraryWorkerTests
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
        private readonly LibraryWorker worker = new LibraryWorker();

        [Fact]
        public void DeliversResultsInOrderOnlyWhenAsked()
        {
            var results = new List<int>();
            worker.Run(() => 1, results.Add, _ => { });
            worker.Run(() => 2, results.Add, _ => { });

            Assert.True(worker.Wait(Timeout));
            Assert.Empty(results);
            Assert.True(worker.Busy);
            worker.Deliver();

            Assert.Equal(new[] { 1, 2 }, results);
            Assert.False(worker.Busy);
        }

        [Fact]
        public void AFailedJobIsReportedAndTheNextStillRuns()
        {
            var failures = new List<Exception>();
            var results = new List<int>();
            var failure = new IOException("disk");
            worker.Run<int>(() => throw failure, results.Add, failures.Add);
            worker.Run(() => 3, results.Add, failures.Add);

            Assert.True(worker.Wait(Timeout));
            worker.Deliver();

            Assert.Same(failure, Assert.Single(failures));
            Assert.Equal(new[] { 3 }, results);
        }
    }
}
