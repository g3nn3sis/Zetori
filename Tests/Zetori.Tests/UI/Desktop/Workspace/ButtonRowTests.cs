// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.Tests.UI.Desktop.Workspace
{
    public sealed class ButtonRowTests
    {
        [Fact]
        public void ButtonsThatFitShareTheRowEvenly()
        {
            Assert.Equal(new float?[] { null, null }, Drawn(100, false, 30, 50));
        }

        [Fact]
        public void ALongCaptionTakesRoomFromShortOnes()
        {
            Assert.Equal(new float?[] { 35, 75, 40 }, Drawn(150, false, 25, 65, 30));
        }

        [Fact]
        public void CaptionsWiderThanTheRowShrinkTogether()
        {
            Assert.Equal(new float?[] { 25, 75 }, Drawn(100, false, 50, 150));
        }

        [Fact]
        public void ARowWithOtherControlsKeepsItsOwnLayout()
        {
            Assert.Equal(new float?[] { null, null }, Drawn(100, true, 90, 10));
        }

        [Fact]
        public void RoomTakenByFixedButtonsIsNotShared()
        {
            var row = new ButtonRow();
            row.Begin();
            row.Next(50);
            row.Next(150);
            row.Take(20);
            row.End(120);
            row.Begin();
            Assert.Equal(new float?[] { 25, 75 }, new[] { row.Next(50), row.Next(150) });
        }

        [Fact]
        public void AnEmptyRowIsLeftAlone()
        {
            Assert.Empty(Drawn(100, false));
        }

        private static float?[] Drawn(float available, bool mixed, params float[] captions)
        {
            var row = new ButtonRow();
            row.Begin();
            foreach (float caption in captions) Assert.Null(row.Next(caption));
            if (mixed) row.Mix();
            row.End(available);
            row.Begin();
            return captions.Select(row.Next).ToArray();
        }
    }
}
