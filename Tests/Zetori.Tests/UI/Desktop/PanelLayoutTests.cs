// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;

namespace Zetori.Tests.UI.Desktop
{
    public sealed class PanelLayoutTests
    {
        [Fact]
        public void LayoutAcceptsNonContiguousIdentifiers()
        {
            var layout = new PanelLayout<int>(2, 3, id => id / 10 - 1, index => (index + 1) * 10);
            layout.Arrange(new[] { 0, 0, 0 }, new[] { 50f, 10f, 10f });
            Assert.Equal(new[] { 20, 30, 10 }, layout.Stacked(0));
            layout.SetHidden(30, true);
            Assert.Equal(new[] { 20, 10 }, layout.Order(0, null));
            layout.Lift(20);
            layout.Dock(20, 1, 0, null, true);
            Assert.Equal(new[] { 20 }, layout.Order(1, null, true));
        }

        [Fact]
        public void LayoutRejectsAnInconsistentIdentifierMap()
        {
            Assert.Throws<ArgumentException>(() => new PanelLayout<int>(1, 2, id => id, index => 0));
        }
    }
}
