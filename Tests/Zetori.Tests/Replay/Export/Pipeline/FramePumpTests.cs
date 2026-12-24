// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export.Pipeline;

namespace Zetori.Tests.Replay.Export.Pipeline
{
    public sealed class FramePumpTests
    {
        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

        [Fact]
        public void WritesEveryFrameInTheOrderItWasSubmitted()
        {
            var written = new List<(byte Value, int Frame)>();
            using var pump = new FramePump((frame, index) => written.Add((frame[0], index)), 1, 2);

            for (byte i = 0; i < 20; i++) Send(pump, i);
            pump.Finish();

            Assert.True(SpinWait.SpinUntil(() => pump.Drained, Patience));
            Assert.Null(pump.Failure);
            Assert.Equal(Enumerable.Range(0, 20).Select(i => ((byte)i, i)), written);
            Assert.Equal(20, pump.Written);
        }

        [Fact]
        public void HandsOutNoMoreBuffersWhileTheWriterIsBehind()
        {
            using var gate = new ManualResetEventSlim();
            using var pump = new FramePump((_, _) => gate.Wait(Patience), 4, 2);

            Send(pump, 1);
            Send(pump, 2);
            Assert.False(pump.TryRent(out _));

            gate.Set();

            Assert.True(SpinWait.SpinUntil(() => pump.Written == 2, Patience));
            Assert.True(pump.TryRent(out byte[] buffer));
            Assert.Equal(4, buffer.Length);
        }

        [Fact]
        public void ReusesABufferThatIsHandedBackUnwritten()
        {
            using var pump = new FramePump((_, _) => { }, 4, 1);
            Assert.True(pump.TryRent(out byte[] first));
            Assert.False(pump.TryRent(out _));

            pump.Return(first);

            Assert.True(pump.TryRent(out byte[] again));
            Assert.Same(first, again);
        }

        [Fact]
        public void ReportsAFailedWriteAndStopsTakingFrames()
        {
            using var pump = new FramePump((_, _) => throw new IOException("Disk full."), 1, 2);

            Send(pump, 1);

            Assert.True(SpinWait.SpinUntil(() => pump.Failure != null, Patience));
            Assert.Equal("Disk full.", pump.Failure!.Message);
            Assert.False(pump.TryRent(out _));
        }

        [Fact]
        public void RunsTheClosingStepOnlyAfterTheLastFrame()
        {
            var order = new List<string>();
            using var pump = new FramePump((_, index) => order.Add($"frame {index}"), 1, 4, () => order.Add("closed"));

            Send(pump, 1);
            Send(pump, 2);
            pump.Finish();

            Assert.True(SpinWait.SpinUntil(() => pump.Drained, Patience));
            Assert.Equal(new[] { "frame 0", "frame 1", "closed" }, order);
        }

        [Fact]
        public void AbortingDropsWhatIsStillWaitingAndDoesNotCloseCleanly()
        {
            using var started = new ManualResetEventSlim();
            using var gate = new ManualResetEventSlim();
            int written = 0;
            bool closed = false;
            var pump = new FramePump((_, _) =>
            {
                started.Set();
                gate.Wait(Patience);
                Interlocked.Increment(ref written);
            }, 1, 4, () => closed = true);
            Send(pump, 1);
            Send(pump, 2);
            Assert.True(started.Wait(Patience));

            pump.Abort();
            gate.Set();
            pump.Dispose();

            Assert.Equal(1, written);
            Assert.False(closed);
            Assert.False(pump.TryRent(out _));
        }

        private static void Send(FramePump pump, byte value)
        {
            byte[] buffer = Array.Empty<byte>();
            Assert.True(SpinWait.SpinUntil(() => pump.TryRent(out buffer), Patience));
            buffer[0] = value;
            pump.Submit(buffer);
        }
    }
}
