// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Sections.Controls;

namespace Zetori.Tests.UI.Sections
{
    public sealed class PresetListTests
    {
        private static readonly PresetList<float> speeds = new PresetList<float>(("Slow", 0.5f), ("Normal", 1f));

        [Fact]
        public void APresetValueShowsItsOwnNameAndNoCustomChoice()
        {
            Assert.Equal(1, speeds.IndexOf(1f));
            Assert.Equal(new[] { "Slow", "Normal" }, speeds.Labels(1f));
        }

        [Fact]
        public void AValueNoPresetHasShowsAsCustom()
        {
            Assert.Equal(2, speeds.IndexOf(3f));
            Assert.Equal(new[] { "Slow", "Normal", "Custom" }, speeds.Labels(3f));
        }

        [Fact]
        public void ChoosingCustomKeepsTheValue()
        {
            Assert.Equal(3f, speeds.Pick(2, 3f));
            Assert.Equal(0.5f, speeds.Pick(0, 3f));
        }
    }
}
