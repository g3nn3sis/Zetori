// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using Xunit;
using Zetori.Replay.Export.Pipeline;

namespace Zetori.Tests.Replay.Export.Pipeline
{
    public sealed class EncoderProcessTests
    {
        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
        private static readonly string Shell = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        private static readonly string Echo = Path.Combine(Environment.SystemDirectory, "findstr.exe");

        [Fact]
        public void PassesWhatItIsGivenThroughWithNothingInFront()
        {
            Encoding? before = UseAMarkedInputEncoding();
            try
            {
                using var process = new EncoderProcess(Echo, "\"^\"");
                byte[] line = Encoding.ASCII.GetBytes("abc\r\n");

                process.Input.Write(line, 0, line.Length);
                process.CloseInput();

                Assert.True(process.WaitForExit(Patience));
                Assert.Equal(0, process.ExitCode);
                Assert.Equal("abc", process.Messages);
            }
            finally
            {
                if (before != null) Console.InputEncoding = before;
            }
        }

        [Fact]
        public void KeepsTheExitCodeAndWhatWentWrong()
        {
            using var process = new EncoderProcess(Shell, "/c echo bad input 1>&2 & exit 3");

            Assert.True(process.WaitForExit(Patience));

            Assert.Equal(3, process.ExitCode);
            Assert.Equal("bad input", process.Messages.Trim());
        }

        [Fact]
        public void ReadsProgressAndLeavesItOutOfTheMessages()
        {
            using var process = new EncoderProcess(Shell, "/c echo frame=42& echo fps=30.0& echo speed=1.5x");

            Assert.True(process.WaitForExit(Patience));

            Assert.Equal((42, 1.5), (process.FramesEncoded, process.Speed));
            Assert.Empty(process.Messages);
        }

        [Fact]
        public void KillingEndsAProcessThatIsStillWaitingForFrames()
        {
            var process = new EncoderProcess(Echo, "\"^\"");
            Assert.False(process.HasExited);

            process.Kill();

            Assert.True(process.WaitForExit(Patience));
            process.Dispose();
        }

        [Fact]
        public void RunsAShortCommandAndReturnsItsOutput()
        {
            (int code, string output) = EncoderProcess.Run(Shell, "/c echo one& echo two 1>&2", Patience);

            Assert.Equal(0, code);
            Assert.Contains("one", output);
            Assert.Contains("two", output);
        }

        [Fact]
        public void CancellingAProbeStopsTheRunningCommand()
        {
            using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

            Assert.Throws<OperationCanceledException>(() => EncoderProcess.Run(Echo, "\"^\"", Patience, cancellation.Token));
        }

        [Fact]
        public void GivesUpOnACommandThatNeverEnds()
        {
            Assert.Throws<TimeoutException>(() => EncoderProcess.Run(Echo, "\"^\"", TimeSpan.FromMilliseconds(200)));
        }

        private static Encoding? UseAMarkedInputEncoding()
        {
            try
            {
                Encoding before = Console.InputEncoding;
                Console.InputEncoding = Encoding.UTF8;
                return before;
            }
            catch (IOException) { return null; }
        }
    }
}
