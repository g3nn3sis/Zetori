// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config.Keys;
using Zetori.Base.Config;
using Xunit;

namespace Zetori.Tests.Base.Config
{
    public sealed class PresetTests : IDisposable
    {
        private readonly string folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        [Fact]
        public void SaveRenameAndDeletePreserveOtherPresetsAndRejectReservedNames()
        {
            var store = new PresetStore(folder);
            store.Save("Evening", "v1");
            store.Save("Evening", "v2");
            store.Save("Morning", "v3");
            Assert.False(store.Rename("Evening", "Morning"));
            Assert.True(store.Rename("Evening", "Sunset"));
            Assert.Equal("v2", store.Read("Sunset"));
            Assert.Equal("v3", store.Read("Morning"));
            Assert.Throws<ArgumentException>(() => store.Save("default", ""));
            Assert.Throws<ArgumentException>(() => store.Delete("../outside"));
            store.Delete("Sunset");
            Assert.Equal("Morning", Assert.Single(store.Names()));
        }

        [Fact]
        public void PresetKeysAndDefaultsSurviveRestartRenameAndRemoval()
        {
            string keys = Path.Combine(folder, "PresetKeys.txt");
            string defaults = Path.Combine(folder, "PresetDefaults.txt");
            var slots = new PresetShortcuts<ConsoleKey>(keys, 4);
            slots.SetKey(2, ConsoleKey.F7);
            slots.SetPreset(2, "Match");
            var selection = new PresetSelection<DayOfWeek>(defaults);
            selection.Set(DayOfWeek.Friday, "Match");
            Assert.Equal("3=F7=Match", File.ReadAllLines(keys)[2]);
            Assert.Equal("Friday=Match", File.ReadAllLines(defaults)[0]);
            slots.Renamed("match", "Final");
            selection.Renamed("match", "Final");
            var restored = new PresetShortcuts<ConsoleKey>(keys, 4);
            Assert.Equal("Final", restored.Pressed(key => key == ConsoleKey.F7));
            Assert.Equal("Final", new PresetSelection<DayOfWeek>(defaults).Get(DayOfWeek.Friday));
            restored.Removed("Final");
            selection.Removed("Final");
            Assert.Null(new PresetShortcuts<ConsoleKey>(keys, 4).PresetOf(2));
            Assert.Null(new PresetSelection<DayOfWeek>(defaults).Get(DayOfWeek.Friday));
        }

        [Fact]
        public void ASlotWithoutAKeyCanBeTakenOnceEverySlotHoldsAPreset()
        {
            var slots = new PresetShortcuts<ConsoleKey>(Path.Combine(folder, "PresetKeys.txt"), 2);
            Assert.Equal(0, slots.FreeSlot());
            slots.SetPreset(0, "Match");
            Assert.Equal(1, slots.FreeSlot());
            slots.SetPreset(1, "Final");
            slots.SetKey(0, ConsoleKey.F7);
            Assert.Equal(1, slots.FreeSlot());
            slots.SetKey(1, ConsoleKey.F8);
            Assert.Null(slots.FreeSlot());
        }

        [Fact]
        public void TypingANameOneLetterAtATimeKeepsItsSpaces()
        {
            string typed = string.Empty;
            foreach (char letter in " My: Match-Day ") typed = PresetStore.Typed(typed + letter);
            Assert.Equal("My Match-Day ", typed);
            Assert.Equal("My Match-Day", PresetStore.Sanitize(typed));
        }

        [Fact]
        public void OnlyActiveOverlappingShortcutsConflict()
        {
            var map = new ShortcutMap<ConsoleKey, int>((a, b) => (a & b) != 0);
            ConsoleKey key = ConsoleKey.F7;
            map.Add("First", () => ConsoleKey.F7, 1);
            map.Add("Second", () => ConsoleKey.F7, 2);
            Assert.Empty(map.Conflicts);
            map.Add("Third", () => key, 2);
            Assert.Equal("F7: Second, Third", Assert.Single(map.Conflicts));
            key = default;
            Assert.Empty(map.Conflicts);
        }

        [Fact]
        public void ConflictsUseTheGivenKeyNames()
        {
            var map = new ShortcutMap<ConsoleKey, int>((_, _) => true, nameOf: key => key.ToString().Substring(1));
            map.Add("Select Player 1", () => ConsoleKey.D1, 0);
            Assert.Empty(map.Conflicts);
            map.Add("Photo", () => ConsoleKey.D1, 0);
            Assert.Equal("1: Select Player 1, Photo", Assert.Single(map.Conflicts));
        }

        public void Dispose()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}
