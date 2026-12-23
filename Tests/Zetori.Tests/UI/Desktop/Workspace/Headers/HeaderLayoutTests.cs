// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Headers;

namespace Zetori.Tests.UI.Desktop.Workspace.Headers
{
    public sealed class HeaderLayoutTests
    {
        [Theory]
        [InlineData(110, 200, true, false, true, true, true, true, false, false)]
        [InlineData(330, 90, true, false, true, true, true, true, true, true)]
        [InlineData(170, 60, false, false, true, true, false, true, true, true)]
        [InlineData(110, 60, false, false, true, true, true, true, false, false)]
        [InlineData(110, 60, false, true, false, false, true, true, false, false)]
        [InlineData(80, 200, false, false, true, true, false, false, false, false)]
        public void HeaderButtonsKeepTheTitleReadable(float available, float title, bool always, bool offers,
            bool maximize, bool pin, bool menu, bool shownClose, bool shownMaximize, bool shownPin)
        {
            HeaderFit fit = HeaderLayout.Fit(available, title, 20, always, offers, true, maximize, pin);
            Assert.Equal((menu, shownClose, shownMaximize, shownPin), (fit.Menu, fit.Close, fit.Maximize, fit.Pin));
        }

        [Fact]
        public void AHeaderWithNothingToShowStaysEmpty()
        {
            HeaderFit fit = HeaderLayout.Fit(400, 60, 20, false, false, false, false, false);
            Assert.Equal(0, fit.Count);
        }
    }
}
