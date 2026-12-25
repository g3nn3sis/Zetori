// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop;
using Zetori.UI.Desktop.Workspace.Docking;

namespace Zetori.Tests.UI.Desktop.Workspace.Docking
{
    public sealed class HeightShareTests
    {
        private const float Gap = DockingOptions.Gap;

        [Fact]
        public void APanelStackThatFitsIsLeftAlone()
        {
            Assert.Equal(float.PositiveInfinity, HeightShare.Cap(new[] { 100f, 200f }, 6, 306));
            Assert.Equal(float.PositiveInfinity, HeightShare.Cap(Array.Empty<float>(), 6, 0));
        }

        [Fact]
        public void OnlyTheTallestPanelsGiveUpHeight()
        {
            Assert.Equal(500, HeightShare.Cap(new[] { 24f, 2000f, 24f }, 0, 548));
            Assert.Equal(350, HeightShare.Cap(new[] { 100f, 900f, 200f, 400f }, 0, 1000));
        }

        [Fact]
        public void EveryPanelInAnOverfullColumnStaysOnTheScreen()
        {
            var layout = new ColumnLayout(2, 5);
            layout.Arrange(new[] { 0, 0, 0, 1, 0 }, new[] { 0f, 1f, 2f, 0f, 3f });
            layout.SetHidden(4, true);
            float[] wanted = { 1500f, 22f, 700f, 900f, 5000f }, caps = new float[5], placed = new float[5];
            const float Room = 1000;
            layout.ShareHeights(wanted, Room, null, caps);
            Assert.Equal(float.PositiveInfinity, caps[3]);
            float[] heights = wanted.Select((height, i) => Math.Min(height, caps[i])).ToArray();
            layout.PlaceWithPreview(heights, 0, Room, null, placed);
            Assert.Equal(22, heights[1]);
            Assert.InRange(placed[2] + heights[2], Room - 2, Room);
        }

        [Fact]
        public void ADraggedPanelKeepsItsRoomInTheColumnItHovers()
        {
            var layout = new ColumnLayout(1, 2);
            layout.Arrange(new[] { 0, 0 }, new[] { 0f, 1f });
            layout.Lift(1);
            float[] caps = new float[2];
            layout.ShareHeights(new[] { 900f, 300f }, 1000, (0, 300), caps);
            Assert.Equal(1000 - 300 - Gap, caps[0]);
        }

        [Fact]
        public void AWidePanelIsCappedByBothColumnsItCovers()
        {
            var layout = new PanelLayout<int>(2, 3, id => id, index => index);
            layout.SetWide(0);
            layout.Arrange(new[] { 0, 0, 1 }, new[] { 0f, 1f, 0f });
            layout.Fit(2);
            float[] caps = new float[3];
            layout.ShareHeights(new[] { 400f, 100f, 900f }, 0, 800, caps);
            Assert.Equal(new[] { 400f, float.PositiveInfinity, 400f }, caps);
        }
    }
}
