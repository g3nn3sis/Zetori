// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Library;

namespace Zetori.UI.Sections.Library
{
    internal sealed class LibraryCard
    {
        internal string Name { get; }
        internal string Caption { get; }
        internal Thumbnail Picture { get; }
        internal Action Select { get; }

        internal LibraryCard(ReplayEntry entry, Action<string> select)
        {
            string name = entry.Name;
            Name = name;
            Caption = entry.Info.Notes.Favourite ? $"* {name}" : name;
            Picture = ReplayLibrary.Picture(name);
            Select = () => select(name);
        }
    }
}
