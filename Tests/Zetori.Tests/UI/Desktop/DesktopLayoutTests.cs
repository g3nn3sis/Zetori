// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Xunit;
using Zetori.UI.Desktop.Workspace.Layouts;

namespace Zetori.Tests.UI.Desktop
{
    public sealed class DesktopLayoutTests : IDisposable
    {
        private readonly string directory = Path.Combine(Path.GetTempPath(), "Zetori-" + Guid.NewGuid().ToString("N"));

        [Fact]
        public void ExistingPositionsAndBottomDockingRoundTripThroughTheWorkspace()
        {
            var savedCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                var layout = new DesktopLayout(directory, "desktop");
                layout.Set("Main", 8.125f, 8f, true);
                layout.Set("AutoRefMatch", 340f, 100008f, false);
                var store = new LayoutStore(layout.Publish());
                Assert.Equal((8.125f, 8f, true), store.Restore("Main", 0, 0));
                Assert.Equal((340f, 100008f, false), store.Restore("AutoRefMatch", 0, 0));
                store.Store("Main", 174f, 38.625f, false);
                store.Save();
                Assert.True(layout.Refresh());
                Assert.True(layout.TryRead("Main", out var moved));
                Assert.Equal((174f, 38.625f, false), moved);
                Assert.True(layout.Refresh());
                Assert.True(layout.TryRead("Main", out var unchanged));
                Assert.Equal(moved, unchanged);
            }
            finally { CultureInfo.CurrentCulture = savedCulture; }
        }

        [Fact]
        public void OutgoingWorkspaceCannotOverwriteIncomingPreset()
        {
            var layout = new DesktopLayout(directory, "desktop");
            layout.Set("Replay", 8f, 38f, false);
            string first = layout.Publish();
            var outgoing = new LayoutStore(first);
            outgoing.Store("Replay", 8f, 68f, true);
            layout.Set("Replay", 506f, 8f, true);
            string second = layout.Publish();
            Assert.NotEqual(first, second);
            outgoing.Save();
            Assert.Equal((506f, 8f, true), new LayoutStore(second).Restore("Replay", 0, 0));
            Assert.Equal(first, layout.Publish());
        }

        [Fact]
        public void MissingFileDoesNotReportNewPanelState()
        {
            var layout = new DesktopLayout(directory, "desktop");
            layout.Set("Replay", 8f, 38f, false);
            File.Delete(layout.Publish());
            Assert.False(layout.Refresh());
            Assert.True(layout.TryRead("Replay", out var saved));
            Assert.Equal((8f, 38f, false), saved);
        }

        [Theory]
        [InlineData("")]
        [InlineData("Replay\tNaN\t0\tFalse")]
        [InlineData("Replay\t0\tInfinity\tFalse")]
        [InlineData("Replay\t0\t0\tinvalid")]
        [InlineData("Replay\t1")]
        [InlineData("Replay\t8\t68\tTrue\nReplay\t174\t8\tFalse")]
        public void BrokenSnapshotCannotPartiallyApplyAPanelMove(string replay)
        {
            var layout = new DesktopLayout(directory, "desktop");
            layout.Set("Main", 8f, 8f, true);
            layout.Set("Replay", 8f, 38f, false);
            string file = layout.Publish();
            File.WriteAllLines(file, new[] { "Main\t174\t8\tFalse", replay });
            Assert.False(layout.Refresh());
            Assert.True(layout.TryRead("Main", out var row));
            Assert.Equal((8f, 8f, true), row);

            File.WriteAllLines(file, new[] { "Unknown\t1\t2\tTrue", "Main\t174\t8\tFalse", "Replay\t8\t68\tTrue" });
            Assert.True(layout.Refresh());
            Assert.False(layout.TryRead("Unknown", out _));
            Assert.True(layout.TryRead("Main", out row));
            Assert.Equal((174f, 8f, false), row);
            Assert.True(layout.TryRead("Replay", out var restored));
            Assert.Equal((8f, 68f, true), restored);
        }

        public void Dispose()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
