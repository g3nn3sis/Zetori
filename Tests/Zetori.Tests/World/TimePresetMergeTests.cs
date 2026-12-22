// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.World;

namespace Zetori.Tests.World
{
    public sealed class TimePresetMergeTests
    {
        [Fact]
        public void ImportedPresetsGoFirstAndReplaceTheirNamesakes()
        {
            List<TimePreset> saved = Presets("Dawn", "Dusk");
            List<TimePreset> added = TimePresetMerge.Into(saved, Presets("Noon", "DUSK"), 5);
            Assert.Equal(new[] { "Noon", "DUSK" }, Names(added));
            Assert.Equal(new[] { "Noon", "DUSK", "Dawn" }, Names(saved));
        }

        [Fact]
        public void AFullListKeepsItsPresetsAndReportsOnlyWhatFitted()
        {
            List<TimePreset> saved = Presets("Dawn", "Dusk");
            List<TimePreset> added = TimePresetMerge.Into(saved, Presets("Noon", "Night", "dusk"), 3);
            Assert.Equal(new[] { "Noon", "dusk" }, Names(added));
            Assert.Equal(new[] { "Noon", "dusk", "Dawn" }, Names(saved));
        }

        [Fact]
        public void NothingIsAddedWhenThereIsNoRoom()
        {
            List<TimePreset> saved = Presets("Dawn", "Dusk");
            Assert.Empty(TimePresetMerge.Into(saved, Presets("Noon"), 2));
            Assert.Equal(new[] { "Dawn", "Dusk" }, Names(saved));
        }

        private static List<TimePreset> Presets(params string[] names) => names.Select(name => new TimePreset(name, 0, false)).ToList();

        private static IEnumerable<string> Names(IEnumerable<TimePreset> presets) => presets.Select(preset => preset.Name);
    }
}
