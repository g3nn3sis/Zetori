// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI;

namespace Zetori.Tests.UI
{
    public sealed class PanelRowTests
    {
        [Fact]
        public void NestedRowsCloseInReverseOrderWhenDrawingFails()
        {
            var order = new List<int>();
            void Draw()
            {
                using var outer = new PanelRow(() => order.Add(1));
                using var inner = new PanelRow(() => order.Add(2));
                throw new InvalidOperationException();
            }

            Assert.Throws<InvalidOperationException>(Draw);
            Assert.Equal(new[] { 2, 1 }, order);
        }

        [Fact]
        public void SearchRowsNeedNoClosingCallback()
        {
            using var row = default(PanelRow);
        }
    }
}
