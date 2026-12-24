// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.Replay.CameraPaths
{
    internal sealed class PathTrack
    {
        internal const float ReplaceWindow = 0.05f;
        internal const float MinimumSpeed = 0.1f;
        internal const float MaximumSpeed = 8f;

        private readonly List<PathKeyframe> keyframes = new List<PathKeyframe>();
        private int nextId = 1;
        private float speed = 1f;

        internal PathTrack(string name) => Name = name;

        internal string Name { get; set; }
        internal bool ConstantSpeed { get; set; }
        internal bool Loop { get; set; }
        internal float LoopStart { get; set; }
        internal float LoopEnd { get; set; }
        internal int Revision { get; private set; }
        internal IReadOnlyList<PathKeyframe> Keyframes => keyframes;
        internal bool IsEmpty => keyframes.Count == 0;

        internal float Speed
        {
            get => speed;
            set => speed = float.IsNaN(value) ? 1f : Math.Max(MinimumSpeed, Math.Min(MaximumSpeed, value));
        }

        internal PathKeyframe Add(float time, CameraShot shot)
        {
            int near = keyframes.FindIndex(existing => Math.Abs(existing.Time - time) <= ReplaceWindow);
            PathKeyframe added;
            if (near >= 0)
            {
                added = keyframes[near];
                added.Time = time;
                added.Shot = shot;
            }
            else
            {
                added = new PathKeyframe(nextId++, time, shot);
                keyframes.Add(added);
            }
            Changed();
            return added;
        }

        internal PathKeyframe Insert(PathKeyframe template, float time)
        {
            PathKeyframe added = template.Copy(nextId++);
            added.Time = Math.Max(0f, time);
            keyframes.Add(added);
            Changed();
            return added;
        }

        internal PathKeyframe? Find(int id) => keyframes.Find(keyframe => keyframe.Id == id);

        internal bool Remove(int id)
        {
            bool removed = keyframes.RemoveAll(keyframe => keyframe.Id == id) > 0;
            if (removed) Changed();
            return removed;
        }

        internal void Clear()
        {
            keyframes.Clear();
            Changed();
        }

        internal void Changed()
        {
            keyframes.Sort(Order);
            Revision++;
        }

        internal PathTrack Clone(string name)
        {
            var clone = new PathTrack(name)
            {
                ConstantSpeed = ConstantSpeed,
                Loop = Loop,
                LoopStart = LoopStart,
                LoopEnd = LoopEnd,
                Speed = Speed,
                nextId = nextId
            };
            foreach (PathKeyframe keyframe in keyframes) clone.keyframes.Add(keyframe.Copy(keyframe.Id));
            return clone;
        }

        private static int Order(PathKeyframe first, PathKeyframe second)
        {
            int byTime = first.Time.CompareTo(second.Time);
            return byTime != 0 ? byTime : first.Id.CompareTo(second.Id);
        }
    }
}
