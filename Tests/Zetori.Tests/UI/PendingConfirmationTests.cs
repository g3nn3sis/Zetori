// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI;

namespace Zetori.Tests.UI
{
    public sealed class PendingConfirmationTests
    {
        private readonly PendingConfirmation pending = new PendingConfirmation();
        private int accepted;

        [Fact]
        public void AskingDoesNotRunTheAction()
        {
            pending.Ask(Question());
            Assert.NotNull(pending.Current);
            Assert.Equal(0, accepted);
        }

        [Fact]
        public void AcceptingRunsTheActionOnce()
        {
            pending.Ask(Question());
            pending.Accept();
            pending.Accept();
            Assert.Null(pending.Current);
            Assert.Equal(1, accepted);
        }

        [Fact]
        public void CancellingNeverRunsTheAction()
        {
            pending.Ask(Question());
            pending.Cancel();
            pending.Accept();
            Assert.Null(pending.Current);
            Assert.Equal(0, accepted);
        }

        [Fact]
        public void ASecondQuestionDoesNotReplaceTheOneShown()
        {
            Confirmation first = Question();
            pending.Ask(first);
            pending.Ask(Question());
            Assert.Same(first, pending.Current);
        }

        [Fact]
        public void AFailingActionStillClosesTheQuestion()
        {
            pending.Ask(new Confirmation("Delete", "Deleted for good.", () => throw new InvalidOperationException()));
            Assert.Throws<InvalidOperationException>(pending.Accept);
            Assert.Null(pending.Current);
        }

        private Confirmation Question() => new Confirmation("Delete", "Deleted for good.", () => accepted++);
    }
}
