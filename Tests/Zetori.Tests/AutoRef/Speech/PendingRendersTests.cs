// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Speech;

namespace Zetori.Tests.AutoRef.Speech
{
    public sealed class PendingRendersTests
    {
        private readonly PendingRenders<string, string> renders = new PendingRenders<string, string>();
        private readonly Dictionary<string, string> collected = new Dictionary<string, string>();

        [Fact]
        public void ARenderNobodyWaitedForIsStillCollected()
        {
            var two = new TaskCompletionSource<string?>();
            renders.Start("2", () => two.Task);
            renders.Start("1", () => new TaskCompletionSource<string?>().Task);

            two.SetResult("two");
            renders.Collect(collected.Add);

            Assert.Equal("two", collected["2"]);
        }

        [Fact]
        public void ALineAlreadyRenderingIsNotRenderedTwice()
        {
            var source = new TaskCompletionSource<string?>();
            int started = 0;
            Task<string?> Render()
            {
                started++;
                return source.Task;
            }

            Task<string?> first = renders.Start("2", Render);
            Task<string?> second = renders.Start("2", Render);

            Assert.Same(first, second);
            Assert.Equal(1, started);
        }

        [Fact]
        public void AFailedRenderIsForgottenSoItCanBeTriedAgain()
        {
            var failed = new TaskCompletionSource<string?>();
            renders.Start("2", () => failed.Task);
            failed.SetResult(null);
            renders.Collect(collected.Add);

            Assert.Empty(collected);
            Assert.True(renders.Idle);
        }

        [Fact]
        public void AnUnfinishedRenderKeepsRunning()
        {
            renders.Start("2", () => new TaskCompletionSource<string?>().Task);
            renders.Collect(collected.Add);

            Assert.Empty(collected);
            Assert.False(renders.Idle);
        }
    }
}
