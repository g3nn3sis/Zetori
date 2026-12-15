// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;

namespace Zetori.Tests.UI.Desktop
{
    public sealed class FrameworkTests
    {
        [Fact]
        public void UndoRedoPreserveBoundValuesAndDiscardAbandonedChanges()
        {
            int value = 1;
            var edits = new EditHistory();
            var binding = new Binding<int>(edits, () => value, next => value = next);
            binding.Value = 1;
            Assert.False(edits.CanUndo);
            binding.Value = 4;
            edits.Undo();
            Assert.Equal(1, value);
            edits.Redo();
            Assert.Equal(4, value);
            edits.Undo();
            binding.Value = 8;
            Assert.False(edits.CanRedo);
            Assert.Equal(8, value);
        }

        [Fact]
        public void FailedUndoLeavesCursorAndHistoryIntact()
        {
            var edits = new EditHistory();
            bool fail = true;
            edits.Execute(() => fail = true, () =>
            {
                if (fail) throw new InvalidOperationException();
            });
            Assert.Throws<InvalidOperationException>(edits.Undo);
            Assert.True(edits.CanUndo);
            fail = false;
            edits.Undo();
            Assert.True(edits.CanRedo);
        }

        [Fact]
        public void LanguagesAreIndependentAndMissingKeysRemainReadable()
        {
            var text = new Translations { Language = "de" };
            text.Register("DE", new Dictionary<string, string> { ["Window"] = "Fenster" });
            Assert.Equal("Fenster", text["Window"]);
            Assert.Equal("Help", text["Help"]);
            text.Language = "en";
            Assert.Equal("Window", text["Window"]);
        }

        [Fact]
        public void LayoutRestoresCoordinatesAndIgnoresInvalidLines()
        {
            string path = Path.GetTempFileName();
            try
            {
                var store = new LayoutStore(path);
                store.Store("settings", 9.25f, 11.75f, false);
                store.Save();
                File.AppendAllText(path, "settings\tInfinity\t0\ttrue\nother\tNaN\t0\tfalse\n");
                var restored = new LayoutStore(path);
                Assert.Equal((9.25f, 11.75f, false), restored.Restore("settings", 0f, 0f));
                Assert.Equal((8f, 9f, true), restored.Restore("other", 8f, 9f));
            }
            finally { File.Delete(path); }
        }
    }
}
