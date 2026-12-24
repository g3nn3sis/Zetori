// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class RenderQueueOverwriteTests
    {
        [Fact]
        public void AFailedJobAllowedToOverwriteWaitsAgain()
        {
            var queue = new RenderQueue();
            int id = queue.Add(ExportJobs.Job()).Id;
            queue.Start(id);
            queue.Fail(id, "The file exists.");

            Assert.True(queue.AllowOverwrite(id));

            RenderQueueItem item = queue.Find(id)!;
            Assert.Equal((RenderItemState.Waiting, true, string.Empty), (item.State, item.Job.OverwriteConfirmed, item.Error));
        }

        [Fact]
        public void ARunningJobCannotBeChanged()
        {
            var queue = new RenderQueue();
            int id = queue.Add(ExportJobs.Job()).Id;
            queue.Start(id);

            Assert.False(queue.AllowOverwrite(id));

            Assert.False(queue.Find(id)!.Job.OverwriteConfirmed);
        }

        [Fact]
        public void ClaimsTheFilesThatUnfinishedJobsWillWrite()
        {
            var queue = new RenderQueue();
            RenderQueueItem item = queue.Add(ExportJobs.Job());

            Assert.True(queue.Claims(@"C:\Videos\CLIP.mp4"));
            Assert.False(queue.Claims(@"C:\Videos\other.mp4"));
            queue.Start(item.Id);
            queue.Complete(item.Id);
            Assert.False(queue.Claims(@"C:\Videos\clip.mp4"));
        }
    }
}
