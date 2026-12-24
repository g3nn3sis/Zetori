// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class RenderQueueTests
    {
        private static RenderQueue Queue(int jobs)
        {
            var queue = new RenderQueue();
            for (int i = 0; i < jobs; i++) queue.Add(ExportJobs.Job());
            return queue;
        }

        [Fact]
        public void RunsOneJobAtATimeInOrder()
        {
            RenderQueue queue = Queue(2);

            Assert.Equal(1, queue.Next?.Id);
            Assert.True(queue.Start(1));
            Assert.False(queue.Start(2));
            Assert.Null(queue.Next);
            Assert.Equal(1, queue.Active?.Id);
            Assert.True(queue.Complete(1));
            Assert.Null(queue.Active);
            Assert.Equal(2, queue.Next?.Id);
        }

        [Fact]
        public void APausedJobKeepsItsPlace()
        {
            RenderQueue queue = Queue(2);
            queue.Start(1);

            Assert.True(queue.Pause(1));
            Assert.Null(queue.Next);
            Assert.False(queue.Start(2));
            Assert.False(queue.Complete(1));
            Assert.True(queue.Resume(1));
            Assert.Equal(RenderItemState.Running, queue.Find(1)?.State);
            Assert.False(queue.Pause(2));
        }

        [Fact]
        public void FailedAndCancelledJobsCanBeRetried()
        {
            RenderQueue queue = Queue(2);
            queue.Start(1);

            Assert.True(queue.Fail(1, "The encoder stopped."));
            Assert.Equal("The encoder stopped.", queue.Find(1)?.Error);
            Assert.True(queue.Cancel(2));
            Assert.Null(queue.Next);
            Assert.True(queue.Retry(1));
            Assert.True(queue.Retry(2));
            Assert.Equal(string.Empty, queue.Find(1)?.Error);
            Assert.Equal(1, queue.Next?.Id);
        }

        [Fact]
        public void FinishedJobsStayFinished()
        {
            RenderQueue queue = Queue(1);
            queue.Start(1);
            queue.Complete(1);

            Assert.False(queue.Cancel(1));
            Assert.False(queue.Retry(1));
            Assert.False(queue.Start(1));
            Assert.False(queue.Fail(1, "late"));
            Assert.False(queue.Cancel(9));
        }

        [Fact]
        public void AnActiveJobMustBeCancelledBeforeItIsRemoved()
        {
            RenderQueue queue = Queue(1);
            queue.Start(1);

            Assert.False(queue.Remove(1));
            Assert.True(queue.Cancel(1));
            Assert.True(queue.Remove(1));
            Assert.Empty(queue.Items);
            Assert.Equal(2, queue.Add(ExportJobs.Job()).Id);
        }

        [Fact]
        public void ReorderingChangesWhatRunsNext()
        {
            RenderQueue queue = Queue(3);

            Assert.True(queue.Move(3, 0));
            Assert.Equal(new[] { 3, 1, 2 }, queue.Items.Select(item => item.Id));
            Assert.True(queue.Move(3, 99));
            Assert.True(queue.Move(2, -4));
            Assert.Equal(new[] { 2, 1, 3 }, queue.Items.Select(item => item.Id));
            Assert.Equal(2, queue.Next?.Id);
            Assert.False(queue.Move(9, 0));
        }

        [Fact]
        public void RestoredJobsThatWereActiveWaitAgain()
        {
            var queue = new RenderQueue(new[]
            {
                new RenderQueueItem(4, ExportJobs.Job(), RenderItemState.Running),
                new RenderQueueItem(7, ExportJobs.Job(), RenderItemState.Paused),
                new RenderQueueItem(2, ExportJobs.Job(), RenderItemState.Failed, "no space")
            });

            Assert.Equal(
                new[] { RenderItemState.Waiting, RenderItemState.Waiting, RenderItemState.Failed },
                queue.Items.Select(item => item.State));
            Assert.Equal(4, queue.Next?.Id);
            Assert.Equal(8, queue.Add(ExportJobs.Job()).Id);
        }
    }
}
