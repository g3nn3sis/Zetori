// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;

namespace Zetori.Tests.UI.Desktop
{
    public sealed class WindowStateTests : IDisposable
    {
        private readonly string directory = Path.Combine(Path.GetTempPath(), "Zetori-" + Guid.NewGuid().ToString("N"));

        [Fact]
        public void SavedWindowStateSurvivesAPublishAndAnUnrelatedMove()
        {
            var layout = new DesktopLayout(directory, "desktop");
            layout.Set("Main", 8f, 8f, true);
            layout.LoadState("@panel\tCamera\tclosed=true\n@column\tleft\t0\t220\npanels\t340\t8\tTrue");
            string file = layout.Publish();
            Assert.True(layout.Refresh());
            layout.Set("Main", 174f, 8f, true);
            Assert.Contains("@panel\tCamera\tclosed=true", File.ReadAllLines(layout.Publish()));
            Assert.Equal("@panel\tCamera\tclosed=true\n@column\tleft\t0\t220\npanels\t340\t8\tTrue", layout.State);
            Assert.NotEqual(file, layout.Current);
        }

        [Theory]
        [InlineData(true, 500f)]
        [InlineData(false, 8f)]
        public void FreePlaceMovesAPanelOnlyWhenPanelsAreNotSnapped(bool free, float expected)
        {
            var layout = new DesktopLayout(directory, "desktop");
            layout.Set("Main", 8f, 8f, true);
            File.WriteAllLines(layout.Publish(), new[] { "Main\t8\t8\tTrue", "@panel\tMain\tpinned=true\tfree=500,8" });
            Assert.True(layout.Refresh(free));
            Assert.True(layout.TryRead("Main", out var row));
            Assert.Equal(expected, row.X);
            Assert.Equal("@panel\tMain\tpinned=true", layout.State);
        }

        [Fact]
        public void CapturedStateDropsFreePlacesAndKnownRows()
        {
            var layout = new DesktopLayout(directory, "desktop");
            layout.Set("Main", 8f, 8f, true);
            File.WriteAllLines(layout.Publish(), new[] { "Main\t8\t8\tTrue", "@panel\tMain\tfree=500,8", "@panel\tCamera\tfree=1,2\thost=Main" });
            layout.CaptureState();
            Assert.Equal("@panel\tCamera\thost=Main", layout.State);
        }

        [Fact]
        public void RemovingEveryRowReportsAReset()
        {
            var layout = new DesktopLayout(directory, "desktop");
            layout.Set("Main", 8f, 8f, true);
            File.WriteAllLines(layout.Publish(), new[] { "@column\tleft\t0\t220" });
            Assert.False(layout.Refresh());
            Assert.True(layout.Cleared);
        }

        [Fact]
        public void OnlyPanelsSavedAsClosedAreReportedClosed()
        {
            var closed = WindowState.Closed("@panel\tCamera\tclosed=true\n@panel\tMain\tclosed=false\n@panel\tReplay\tpinned=true\n@column\tleft\t0\t220");
            Assert.Equal(new[] { "Camera" }, closed);
        }

        public void Dispose()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
