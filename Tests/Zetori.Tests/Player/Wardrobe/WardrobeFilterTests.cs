// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player.Wardrobe;
using Zetori.UI.Sections;
using Zetori.UI;

namespace Zetori.Tests.Player.Wardrobe
{
    public sealed class WardrobeFilterTests
    {
        [Fact]
        public void WardrobeGetsNoUnopenedDotAndLeavesHomeAlone()
        {
            Assert.True(SectionCatalog.Unmarked(SectionId.Wardrobe));
            Assert.False(SectionCatalog.Unmarked(SectionId.Player));
            Assert.False(SectionCatalog.IsAutoRefPart(SectionId.Wardrobe));
            Assert.Equal("Wardrobe", SectionCatalog.Title(SectionId.Wardrobe));
            Assert.Equal("Zetori Home", SectionCatalog.Title(SectionId.Main));
        }

        [Fact]
        public void EachCategoryContainsItsWholeCollectionInNameOrder()
        {
            var filter = new WardrobeFilter<string>();
            filter.Reset(string.Empty);
            for (int i = 29; i >= 0; i--)
            {
                string name = $"Cap {i:D2}";
                filter.Add(name, name, "Hats", false);
            }
            filter.Add("Gloves", "Gloves", "Hands", true);
            filter.Sort(StringComparer.OrdinalIgnoreCase.Compare);
            Assert.Equal(new[] { "Hands", "Hats" }, filter.Categories);
            Assert.Equal(30, filter.Items("Hats").Count);
            Assert.Equal("Cap 00", filter.Items("Hats")[0]);
            Assert.Equal("Cap 29", filter.Items("Hats")[29]);
            Assert.Single(filter.Items("Hands"));
        }

        [Fact]
        public void WearingGroupsEquippedItemsWithoutRemovingThemFromCategories()
        {
            var filter = new WardrobeFilter<string>();
            filter.Reset(string.Empty);
            filter.Add("Scarf", "Scarf", "Chest", true);
            filter.Add("Gloves", "Gloves", "Hands", true);
            filter.Add("Coat", "Coat", "Chest", false);
            filter.Sort(StringComparer.OrdinalIgnoreCase.Compare);
            Assert.Equal(new[] { "Gloves", "Scarf" }, filter.Wearing);
            Assert.Equal(new[] { "Coat", "Scarf" }, filter.Items("Chest"));
        }

        [Theory]
        [InlineData(" red ", 1)]
        [InlineData("HATS", 2)]
        [InlineData("   ", 2)]
        [InlineData("missing", 0)]
        public void SearchMatchesNamesAndCategoryTitles(string query, int count)
        {
            var filter = new WardrobeFilter<int>();
            filter.Reset(query);
            filter.Add(1, "Red cap", "Hats", false);
            filter.Add(2, "Blue cap", "Hats", false);
            Assert.Equal(count, filter.Categories.Sum(category => filter.Items(category).Count));
            Assert.Equal(query.Trim().Length > 0, filter.Searching);
        }

        [Fact]
        public void RefreshRemovesStaleItemsAndEmptyCategories()
        {
            var filter = new WardrobeFilter<int>();
            filter.Reset(string.Empty);
            filter.Add(1, "Hat", "Hats", true);
            filter.Reset(string.Empty);
            filter.Add(2, "Gloves", "Hands", false);
            Assert.Empty(filter.Wearing);
            Assert.Equal(new[] { "Hands" }, filter.Categories);
            Assert.Equal(new[] { 2 }, filter.Items("Hands"));
        }
    }
}
