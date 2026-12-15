// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Toasts;
using Xunit;

namespace Zetori.Tests.UI.Toasts
{
    public sealed class ToastQueueTests
    {
        [Fact]
        public void HoverPausesCountdownAndDuplicateRestartsTheSameEntry()
        {
            var queue = new ToastQueue();
            queue.Add("Saved", ToastKind.Success, 1f);
            ToastEntry entry = Assert.Single(queue.Entries);
            entry.Hovered = true;
            queue.Tick(2f);
            Assert.Equal(1f, entry.Remaining);
            entry.Hovered = false;
            queue.Tick(1f);
            Assert.True(entry.Leaving);
            queue.Add("Saved", ToastKind.Success, 2f);
            Assert.Same(entry, Assert.Single(queue.Entries));
            Assert.False(entry.Leaving);
            Assert.Equal(2f, entry.Remaining);
        }

        [Fact]
        public void OverflowSlidesOutBeforeRemoval()
        {
            var queue = new ToastQueue();
            queue.Add("First", ToastKind.Info, limit: 1);
            queue.Tick(0.5f);
            queue.Add("Next", ToastKind.Warning, limit: 1);
            Assert.True(queue.Entries[0].Leaving);
            queue.Tick(0.1f);
            Assert.InRange(ToastQueue.Motion(queue.Entries[0]).Alpha, 0.01f, 0.99f);
            queue.Tick(0.2f);
            Assert.Equal("Next", Assert.Single(queue.Entries).Message);
        }

        [Fact]
        public void QueueStateIsLocalAndInvalidDurationsCannotPoisonTimers()
        {
            var first = new ToastQueue();
            var second = new ToastQueue();
            first.Add("Notice", ToastKind.Info);
            Assert.Empty(second.Entries);
            Assert.Throws<ArgumentOutOfRangeException>(() => first.Add("Bad", ToastKind.Warning, float.NaN));
            first.Tick(float.NaN);
            Assert.Equal(4f, Assert.Single(first.Entries).Remaining);
        }
    }
}
