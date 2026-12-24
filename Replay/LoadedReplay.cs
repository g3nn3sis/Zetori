// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.CameraPaths;
using Zetori.Replay.Highlights;
using Zetori.Replay.Storage;

namespace Zetori.Replay
{
    internal sealed class LoadedReplay
    {
        internal string Name { get; }
        internal ReplayRecording Recording { get; }
        internal IReadOnlyList<ReplayHighlight> Highlights { get; }
        internal PathLibrary Paths { get; }

        private LoadedReplay(string name, ReplayRecording recording, IReadOnlyList<ReplayHighlight> highlights, PathLibrary paths)
        {
            Name = name;
            Recording = recording;
            Highlights = highlights;
            Paths = paths;
        }

        internal static LoadedReplay Load(string name)
        {
            ReplayRecording recording = ReplayFile.Load(name);
            return new LoadedReplay(name, recording, HighlightFinder.Find(recording), new PathLibrary(name));
        }
    }
}
