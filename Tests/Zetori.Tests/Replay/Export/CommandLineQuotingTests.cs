// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Runtime.InteropServices;
using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class CommandLineQuotingTests
    {
        private static readonly string[] Awkward =
        {
            string.Empty, "plain", @"C:\folder\file.mp4", "two words", @"C:\my folder\", @"ends\\", "say \"hi\"", @"a\""b", "tab\tbed"
        };

        [Theory]
        [InlineData("plain", "plain")]
        [InlineData("", "\"\"")]
        [InlineData("two words", "\"two words\"")]
        [InlineData("C:\\my folder\\", "\"C:\\my folder\\\\\"")]
        [InlineData("a\"b", "\"a\\\"b\"")]
        public void QuotesOnlyWhatNeedsIt(string argument, string expected) => Assert.Equal(expected, CommandLineQuoting.Quote(argument));

        [Fact]
        public void WindowsReadsBackTheSameArguments()
        {
            IntPtr array = CommandLineToArgvW("program " + CommandLineQuoting.Join(Awkward), out int count);
            try
            {
                string?[] read = Enumerable.Range(1, count - 1)
                    .Select(i => Marshal.PtrToStringUni(Marshal.ReadIntPtr(array, i * IntPtr.Size)))
                    .ToArray();
                Assert.Equal(Awkward, read);
            }
            finally { LocalFree(array); }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CommandLineToArgvW(string commandLine, out int count);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);
    }
}
