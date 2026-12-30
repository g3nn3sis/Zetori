// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Xunit;
using Zetori.UI.Desktop.App;
using Zetori.UI.Desktop.Workspace.Docking;

namespace Zetori.Tests.UI.Desktop.App
{
    public sealed class AppFrameTests
    {
        private static readonly AppFrame Room = new AppFrame(10, 10, 1900, 1060);

        private static (float, float, float, float) Of(AppFrame frame) => (frame.X, frame.Y, frame.Width, frame.Height);

        [Fact]
        public void StartsInTheMiddleAndShrinksToASmallScreen()
        {
            Assert.Equal((330f, 140f, 1260f, 800f), Of(AppFrame.Centred(Room)));
            Assert.Equal((0f, 0f, 800f, 500f), Of(AppFrame.Centred(new AppFrame(0, 0, 800, 500))));
        }

        [Fact]
        public void StaysInsideTheRoom()
        {
            Assert.Equal((730f, 310f, 1180f, 760f), Of(new AppFrame(5000, 5000, 1180, 760).Within(Room)));
            Assert.Equal((10f, 10f, 1900f, 1060f), Of(new AppFrame(-50, -50, 9000, 9000).Within(Room)));
            Assert.Equal((AppFrame.LeastWidth, AppFrame.LeastHeight), (new AppFrame(20, 20, 5, 5).Within(Room).Width, new AppFrame(20, 20, 5, 5).Within(Room).Height));
        }

        [Fact]
        public void FoldsDownToTheFootOfTheScreenAndCannotBeDraggedOffIt()
        {
            AppFrame folded = AppFrame.AtFoot(Room, 1120, 84);
            Assert.Equal((400f, 986f, 1120f, 84f), Of(folded));
            Assert.Equal((10f, 10f, 1120f, 84f), Of(folded.Moved(-5000, -5000).Held(Room)));
            Assert.Equal((790f, 986f, 1120f, 84f), Of(folded.Moved(5000, 5000).Held(Room)));
            Assert.Equal((0f, 716f, 800f, 84f), Of(AppFrame.AtFoot(new AppFrame(0, 0, 800, 800), 1120, 84)));
        }

        [Fact]
        public void ResizingMovesOnlyTheHeldEdges()
        {
            var frame = new AppFrame(300, 200, 1000, 600);
            Assert.Equal((300f, 200f, 1100f, 600f), Of(frame.Resized(WindowEdge.Right, 100, 50, Room)));
            Assert.Equal((250f, 200f, 1050f, 640f), Of(frame.Resized(WindowEdge.Left | WindowEdge.Bottom, -50, 40, Room)));
            Assert.Equal((1300f - AppFrame.LeastWidth, 200f, AppFrame.LeastWidth, 600f), Of(frame.Resized(WindowEdge.Left, 5000, 0, Room)));
            Assert.Equal((300f, 10f, 1000f, 790f), Of(frame.Resized(WindowEdge.Top, 0, -5000, Room)));
        }

        [Fact]
        public void SavesTheSameWayInEveryLanguage()
        {
            CultureInfo before = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                string text = new AppFrame(12.5f, 8, 1000, 600).Format();
                Assert.Equal("12.5,8,1000,600", text);
                Assert.True(AppFrame.TryParse(text, out AppFrame read));
                Assert.Equal((12.5f, 8f, 1000f, 600f), Of(read));
            }
            finally { CultureInfo.CurrentCulture = before; }
        }

        [Theory]
        [InlineData("")]
        [InlineData("1,2,3")]
        [InlineData("1,2,x,4")]
        [InlineData("1,2,NaN,4")]
        [InlineData("1,2,0,4")]
        public void IgnoresABrokenSave(string text) => Assert.False(AppFrame.TryParse(text, out _));
    }
}
