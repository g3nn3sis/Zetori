// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.CameraPaths.Editing
{
    internal static class KeyframeEdits
    {
        private const float Apart = 0.001f;

        internal static float Move(PathTrack track, IReadOnlyCollection<int> ids, float delta)
        {
            List<PathKeyframe> chosen = Chosen(track, ids);
            if (chosen.Count == 0) return 0f;
            float applied = Math.Max(delta, -chosen.Min(keyframe => keyframe.Time));
            foreach (PathKeyframe keyframe in chosen) keyframe.Time += applied;
            track.Changed();
            return applied;
        }

        internal static bool SetDuration(PathTrack track, int id, float duration)
        {
            IReadOnlyList<PathKeyframe> keys = track.Keyframes;
            int index = 0;
            while (index < keys.Count && keys[index].Id != id) index++;
            if (index >= keys.Count - 1) return false;
            float shift = keys[index].Time + Math.Max(PathTrack.ReplaceWindow, duration) - keys[index + 1].Time;
            foreach (PathKeyframe keyframe in keys.Skip(index + 1).ToArray()) keyframe.Time += shift;
            track.Changed();
            return true;
        }

        internal static void Retime(PathTrack track, IReadOnlyCollection<int> ids, float pivot, float factor)
        {
            if (factor <= 0f) return;
            foreach (PathKeyframe keyframe in Chosen(track, ids)) keyframe.Time = Math.Max(0f, pivot + (keyframe.Time - pivot) * factor);
            track.Changed();
        }

        internal static void Delete(PathTrack track, IReadOnlyCollection<int> ids)
        {
            foreach (PathKeyframe keyframe in Chosen(track, ids)) track.Remove(keyframe.Id);
        }

        internal static IReadOnlyList<PathKeyframe> Copy(PathTrack track, IReadOnlyCollection<int> ids)
        {
            List<PathKeyframe> chosen = Chosen(track, ids);
            if (chosen.Count == 0) return Array.Empty<PathKeyframe>();
            float first = chosen[0].Time;
            return chosen.Select(keyframe =>
            {
                PathKeyframe copy = keyframe.Copy(keyframe.Id);
                copy.Time -= first;
                return copy;
            }).ToArray();
        }

        internal static IReadOnlyList<int> Paste(PathTrack track, IReadOnlyList<PathKeyframe> clipboard, float at)
        {
            var pasted = new List<int>(clipboard.Count);
            foreach (PathKeyframe source in clipboard)
            {
                float time = Math.Max(0f, at + source.Time);
                foreach (PathKeyframe covered in track.Keyframes.Where(existing =>
                             !pasted.Contains(existing.Id) && Math.Abs(existing.Time - time) <= PathTrack.ReplaceWindow).ToArray())
                    track.Remove(covered.Id);
                pasted.Add(track.Insert(source, time).Id);
            }
            return pasted;
        }

        internal static IReadOnlyList<int> Duplicate(PathTrack track, IReadOnlyCollection<int> ids)
        {
            List<PathKeyframe> chosen = Chosen(track, ids);
            if (chosen.Count == 0) return Array.Empty<int>();
            float first = chosen[0].Time, last = chosen[chosen.Count - 1].Time;
            float gap = chosen.Count > 1 ? (last - first) / (chosen.Count - 1) : 1f;
            return Paste(track, Copy(track, ids), last + Math.Max(PathTrack.ReplaceWindow + Apart, gap));
        }

        internal static float? Previous(PathTrack track, float time)
        {
            for (int i = track.Keyframes.Count - 1; i >= 0; i--)
                if (track.Keyframes[i].Time < time - Apart) return track.Keyframes[i].Time;
            return null;
        }

        internal static float? Next(PathTrack track, float time)
        {
            foreach (PathKeyframe keyframe in track.Keyframes)
                if (keyframe.Time > time + Apart) return keyframe.Time;
            return null;
        }

        private static List<PathKeyframe> Chosen(PathTrack track, IReadOnlyCollection<int> ids) =>
            track.Keyframes.Where(keyframe => ids.Contains(keyframe.Id)).ToList();
    }
}
