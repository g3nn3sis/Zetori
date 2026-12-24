// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Library;

namespace Zetori.UI.Panels.Library
{
    internal sealed class LibraryCard
    {
        internal string Name { get; }
        internal string Caption { get; }
        internal string Line { get; }
        internal string SelectedLine { get; }
        internal string Hint { get; }
        internal Thumbnail Picture { get; }
        internal Action Open { get; }
        internal Action Mark { get; }
        internal Action Select { get; }

        internal LibraryCard(ReplayEntry entry, Action<string> mark, Action<string> select)
        {
            string name = entry.Name;
            string summary = LibraryText.Summary(entry);
            Name = name;
            Caption = entry.Info.Notes.Favourite ? $"* {name}" : name;
            Line = $"{Caption}, {summary}";
            SelectedLine = $"> {Line}";
            Hint = $"{name}: {summary}, {DisplayFormat.FileSize(entry.Size)}. Click to play, right-click to select, Shift+right-click for a range.";
            Picture = ReplayLibrary.Picture(name);
            Open = () => ReplayLibrary.Open(name);
            Mark = () => mark(name);
            Select = () => select(name);
        }
    }
}
