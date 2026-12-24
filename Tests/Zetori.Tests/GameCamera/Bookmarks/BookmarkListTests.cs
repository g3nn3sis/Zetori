// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.GameCamera.Bookmarks;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.GameCamera.Bookmarks
{
    public sealed class BookmarkListTests
    {
        [Fact]
        public void NamesStayUniqueAndUnnamedViewsAreNumbered()
        {
            var list = new BookmarkList();

            list.Add("  Table\tview ", Shot(1f));
            list.Add("Tableview", Shot(2f));
            list.Add("", Shot(3f));

            Assert.Equal(new[] { "Tableview", "Tableview 2", "Position 1" }, list.Items.Select(item => item.Name));
        }

        [Fact]
        public void SavedViewsReadBackUnchanged()
        {
            var list = new BookmarkList();
            list.Add("Lava", Shot(1.25f));

            CameraBookmark read = Assert.Single(BookmarkList.Parse(list.ToLines().Concat(new[] { "broken", "a\tb\tc\td\te\tf\tg\th\ti" })).Items);

            Assert.Equal("Lava", read.Name);
            Assert.Equal(new Float3(1.25f, 2f, 3f), read.Shot.Position);
            Assert.Equal(70f, read.Shot.FieldOfView);
        }

        [Fact]
        public void TheListHasALimit()
        {
            var list = new BookmarkList();
            for (int i = 0; i < BookmarkList.Maximum; i++) Assert.NotNull(list.Add("", Shot(i)));

            Assert.Null(list.Add("One more", Shot(0f)));
        }

        private static CameraShot Shot(float x) => new CameraShot(new Float3(x, 2f, 3f), FloatQuaternion.Identity, 70f);
    }
}
