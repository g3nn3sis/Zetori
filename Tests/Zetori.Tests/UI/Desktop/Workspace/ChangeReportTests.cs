// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.Tests.UI.Desktop.Workspace
{
    public sealed class ChangeReportTests
    {
        private readonly ChangeReport report = new();
        private readonly List<string> seen = new();

        private void Flush() => report.Flush((id, change) => seen.Add(id + " " + change));

        [Fact]
        public void ChangesAreReportedOnceAndSurviveHandlersThatEditTheList()
        {
            report.Observe("a", true, true, null);
            report.Observe("b", true, true, null);
            Flush();
            Assert.Empty(seen);
            report.Observe("a", false, true, null);
            report.Observe("b", true, false, null);
            report.Flush((id, change) =>
            {
                seen.Add(id + " " + change);
                report.Forget("b");
                report.Observe("c", true, true, null);
            });
            Assert.Equal(new[] { "a Closed", "b Collapsed" }, seen);
            Flush();
            Assert.Equal(2, seen.Count);
        }

        [Fact]
        public void EveryStateReportsBothWays()
        {
            report.Observe("a", true, true, null);
            report.Observe("a", false, false, null);
            report.Observe("a", true, true, null);
            Flush();
            Assert.Equal(new[] { "a Closed", "a Collapsed", "a Opened", "a Expanded" }, seen);
        }

        [Fact]
        public void JoiningOrLeavingAWindowReportsNothingAboutThatWindow()
        {
            report.Observe("b", true, true, null);
            report.Observe("b", true, false, "a");
            report.Observe("b", true, true, null);
            Flush();
            Assert.Empty(seen);
        }

        [Fact]
        public void HandingAWindowOverReportsOnlyTheClosedPanel()
        {
            report.Observe("a", true, true, null);
            report.Observe("b", true, true, "a");
            report.Rehost("a", null, "b");
            report.Rehost("b", "a", null);
            report.Rehost("missing", null, "b");
            report.Observe("a", false, true, "b");
            report.Observe("b", true, true, null);
            Flush();
            Assert.Equal(new[] { "a Closed" }, seen);
        }

        [Fact]
        public void AFailingHandlerDoesNotRepeatTheReport()
        {
            report.Observe("a", true, true, null);
            report.Observe("a", false, true, null);
            Assert.Throws<InvalidOperationException>(() => report.Flush((_, _) => throw new InvalidOperationException()));
            Flush();
            Assert.Empty(seen);
        }
    }
}
