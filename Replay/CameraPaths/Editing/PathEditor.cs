// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.Replay.CameraPaths.Editing
{
    internal sealed class PathEditor
    {
        private readonly PathHistory history = new PathHistory();
        private IReadOnlyList<PathKeyframe> clipboard = Array.Empty<PathKeyframe>();
        private bool gesturing;

        internal PathEditor(PathSet set) => Set = set;

        internal PathSet Set { get; }

        internal PathTrack Track => Set.Active;

        internal KeyframeSelection Selection { get; } = new KeyframeSelection();

        internal int Changes { get; private set; }

        internal bool CanUndo => history.CanUndo;

        internal bool CanRedo => history.CanRedo;

        internal bool CanPaste => clipboard.Count > 0;

        internal PathKeyframe? Selected => Selection.Count == 1 ? Track.Find(Selection.Ids.First()) : null;

        internal void Add(float time, CameraShot shot) => Edit(track => Selection.Select(track.Add(time, shot).Id));

        internal void Change(Action<PathKeyframe> change)
        {
            if (Selection.Count == 0) return;
            Edit(track =>
            {
                foreach (PathKeyframe keyframe in track.Keyframes.Where(keyframe => Selection.Contains(keyframe.Id)).ToArray()) change(keyframe);
            });
        }

        internal void ChangeTrack(Action<PathTrack> change) => Edit(change);

        internal void Delete()
        {
            if (Selection.Count > 0) Edit(track => KeyframeEdits.Delete(track, Selection.Ids.ToArray()));
        }

        internal void Clear()
        {
            if (!Track.IsEmpty) Edit(track => track.Clear());
        }

        internal void Duplicate()
        {
            if (Selection.Count > 0) Edit(track => Selection.Replace(KeyframeEdits.Duplicate(track, Selection.Ids.ToArray())));
        }

        internal void Copy()
        {
            if (Selection.Count > 0) clipboard = KeyframeEdits.Copy(Track, Selection.Ids);
        }

        internal void Paste(float at)
        {
            if (CanPaste) Edit(track => Selection.Replace(KeyframeEdits.Paste(track, clipboard, at)));
        }

        internal void Move(float delta)
        {
            if (Selection.Count > 0) Edit(track => KeyframeEdits.Move(track, Selection.Ids, delta));
        }

        internal void BeginGesture()
        {
            if (gesturing) return;
            history.Record(Track);
            gesturing = true;
        }

        internal float Drag(float delta)
        {
            if (Selection.Count == 0 || delta == 0f) return 0f;
            BeginGesture();
            float applied = KeyframeEdits.Move(Track, Selection.Ids, delta);
            Changes++;
            return applied;
        }

        internal void EndGesture() => gesturing = false;

        internal bool Undo() => Restore(history.Undo(Track));

        internal bool Redo() => Restore(history.Redo(Track));

        internal void SwitchPath(int index)
        {
            if (index == Set.ActiveIndex) return;
            Set.ActiveIndex = index;
            Reset();
        }

        internal void NewPath()
        {
            if (Set.Add()) Reset();
        }

        internal void DuplicatePath()
        {
            if (Set.Duplicate()) Reset();
        }

        internal void RemovePath()
        {
            Set.Remove();
            Reset();
        }

        internal int Import(PathSet source)
        {
            int added = Set.Import(source);
            if (added > 0) Reset();
            return added;
        }

        internal bool RenamePath(string name)
        {
            if (!Set.Rename(name)) return false;
            Changes++;
            return true;
        }

        private void Edit(Action<PathTrack> change)
        {
            EndGesture();
            history.Record(Track);
            change(Track);
            Track.Changed();
            Selection.Prune(Track.Keyframes);
            Changes++;
        }

        private bool Restore(PathTrack? restored)
        {
            EndGesture();
            if (restored == null) return false;
            restored.Name = Track.Name;
            Set.Replace(restored);
            Selection.Prune(Track.Keyframes);
            Changes++;
            return true;
        }

        private void Reset()
        {
            EndGesture();
            history.Clear();
            Selection.Clear();
            Changes++;
        }
    }
}
