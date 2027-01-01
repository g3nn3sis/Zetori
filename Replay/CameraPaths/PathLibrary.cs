// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Replay.CameraPaths.Editing;
using Zetori.Replay.Storage;
using Zetori.Shared.Geometry;

namespace Zetori.Replay.CameraPaths
{
    internal sealed class PathLibrary : IDisposable
    {
        private const float SaveDelay = 1f;

        private readonly string name;
        private PathEvaluator? evaluator;
        private PathTrack? evaluated;
        private int seen;
        private int saved;
        private float saveAt = float.PositiveInfinity;

        internal PathLibrary(string replayName)
        {
            name = replayName;
            Editor = new PathEditor(Load(replayName));
        }

        internal PathEditor Editor { get; }

        internal PathSet Set => Editor.Set;

        internal PathTrack Track => Editor.Track;

        internal bool HasPath => !Track.IsEmpty;

        private PathEvaluator Evaluator
        {
            get
            {
                if (evaluator != null && evaluated == Track) return evaluator;
                evaluated = Track;
                return evaluator = new PathEvaluator(Track);
            }
        }

        internal bool TryEvaluate(float time, Func<int, float, Float3?>? targets, out CameraShot shot) => Evaluator.TryEvaluate(time, targets, out shot);

        internal float PlaybackTime(int index) => Evaluator.PlaybackTime(index);

        internal float PlaybackTimeAt(float trackTime) => Evaluator.PlaybackTimeAt(trackTime);

        internal float TrackTime(float playback) => Evaluator.TrackTime(playback);

        internal void Tick()
        {
            if (Editor.Changes != seen)
            {
                seen = Editor.Changes;
                saveAt = Time.unscaledTime + SaveDelay;
            }
            if (Time.unscaledTime >= saveAt) Save();
        }

        public void Dispose()
        {
            if (Editor.Changes != saved) Save();
        }

        internal static void WriteNew(string replayName, PathSet set)
        {
            string path = PathOf(replayName, ReplayFiles.CameraPathsExtension);
            if (File.Exists(path) || !PathSetCodec.Write(path, set)) throw new IOException($"Camera paths for '{replayName}' already exist.");
        }

        private void Save()
        {
            saveAt = float.PositiveInfinity;
            saved = seen = Editor.Changes;
            try
            {
                if (!PathSetCodec.Write(PathOf(name, ReplayFiles.CameraPathsExtension), Set))
                    Log.Warning($"The camera paths of replay '{name}' come from a newer Zetori and were not overwritten.");
            }
            catch (Exception e) { Log.Exception(e, $"Saving the camera paths of replay '{name}' failed"); }
        }

        private static PathSet Load(string replayName)
        {
            string path = PathOf(replayName, ReplayFiles.CameraPathsExtension);
            string backup = PathOf(replayName, ReplayFiles.CameraPathsBackupExtension);
            try
            {
                SidecarState state = PathSetCodec.Read(path, out PathSet set);
                if (state == SidecarState.Loaded)
                {
                    File.Copy(path, backup, overwrite: true);
                    return set;
                }
                if (state == SidecarState.Missing) return Import(replayName);
                if (state == SidecarState.Damaged && PathSetCodec.Read(backup, out PathSet restored) == SidecarState.Loaded)
                {
                    Log.Warning($"The camera paths of replay '{replayName}' were damaged. The copy from the last time it was opened is used.");
                    return restored;
                }
                Log.Warning($"The camera paths of replay '{replayName}' could not be read.");
                return set;
            }
            catch (Exception e)
            {
                Log.Exception(e, $"Loading the camera paths of replay '{replayName}' failed");
                return new PathSet();
            }
        }

        private static PathSet Import(string replayName)
        {
            var set = new PathSet();
            string legacy = PathOf(replayName, ReplayFiles.CameraPathExtension);
            if (!File.Exists(legacy)) return set;
            try { CameraPathFile.Import(legacy, set.Active); }
            catch (Exception e) { Log.Exception(e, $"Loading the camera path of replay '{replayName}' failed"); }
            return set;
        }

        private static string PathOf(string replayName, string extension) => Path.Combine(DataFolders.Replays, replayName + extension);
    }
}
