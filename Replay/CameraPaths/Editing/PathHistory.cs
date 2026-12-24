// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.CameraPaths.Editing
{
    internal sealed class PathHistory
    {
        internal const int Capacity = 100;

        private readonly List<PathTrack> undone = new List<PathTrack>();
        private readonly List<PathTrack> done = new List<PathTrack>();

        internal bool CanUndo => done.Count > 0;

        internal bool CanRedo => undone.Count > 0;

        internal void Record(PathTrack before)
        {
            Push(done, before.Clone(before.Name));
            undone.Clear();
        }

        internal PathTrack? Undo(PathTrack current) => Exchange(done, undone, current);

        internal PathTrack? Redo(PathTrack current) => Exchange(undone, done, current);

        internal void Clear()
        {
            done.Clear();
            undone.Clear();
        }

        private static PathTrack? Exchange(List<PathTrack> from, List<PathTrack> to, PathTrack current)
        {
            if (from.Count == 0) return null;
            PathTrack restored = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            Push(to, current.Clone(current.Name));
            return restored;
        }

        private static void Push(List<PathTrack> stack, PathTrack track)
        {
            if (stack.Count >= Capacity) stack.RemoveAt(0);
            stack.Add(track);
        }
    }
}
