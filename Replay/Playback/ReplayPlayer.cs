// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.GameCamera;
using Zetori.Player;
using Zetori.Replay.CameraPaths;
using Zetori.Mic.Ducking;
using Zetori.Replay.Cosmetics.Puppets;
using Zetori.Replay.Mixer;
using Zetori.Replay.Highlights;
using Zetori.Replay.Studio;
using Zetori.Replay.Storage;
using Zetori.Shared.Geometry;
using Zetori.World;
using UnityEngine;

namespace Zetori.Replay.Playback
{
    internal sealed class ReplayPlayer : IDisposable
    {
        internal const float MinRigLerp = 0.01f;
        internal const float MaxRigLerp = 1f;
        internal const float NormalSpeed = 1f;

        private const float DefaultRigLerp = 0.45f;
        private const float HighlightRepeatWindow = 0.5f;
        private const float HighlightStep = 0.05f;
        private const float FrameEpsilon = 0.001f;

        internal static readonly float[] Speeds = { 0.25f, 0.5f, NormalSpeed, 2f };

        private readonly List<ReplayPuppet> puppets;
        private readonly LiveWorldMask mask = new LiveWorldMask();
        private readonly CosmeticLibrary cosmetics = new CosmeticLibrary();
        private readonly TimeManager.Snapshot? liveEnvironment;
        private EnvironmentState? appliedEnvironment;
        private readonly Func<int, float, Float3?> headOf;
        private int spectated;
        private float? previewEnd;
        private float posedCursor;
        private (float Cursor, bool Playing, CameraMode Camera, int Spectated)? resume;

        internal string Name { get; }
        internal ReplayRecording Recording { get; }
        internal IReadOnlyList<ReplayHighlight> Highlights { get; }
        internal PathLibrary Paths { get; }
        internal ReplayMixer Mixer { get; }
        internal ReplayEdit Edit { get; }
        internal float PosedAt => posedCursor;
        internal float Cursor { get; private set; }
        internal bool Playing { get; set; } = true;
        internal CameraMode Camera { get; set; } = CameraMode.Spectator;
        internal float Speed { get; set; } = NormalSpeed;
        internal bool Freecam => Camera == CameraMode.Freecam;
        internal IReadOnlyList<ReplayPuppet> Puppets => puppets;
        private float rigLerp;

        internal float RigLerp
        {
            get => rigLerp;
            set => rigLerp = Mathf.Clamp(value, MinRigLerp, MaxRigLerp);
        }

        internal ReplayPuppet? Spectated
        {
            get
            {
                ReplayPuppet? puppet = spectated >= 0 && spectated < puppets.Count ? puppets[spectated] : null;
                return puppet != null && puppet.Visible ? puppet : null;
            }
        }

        internal ReplayPlayer(LoadedReplay loaded)
        {
            Name = loaded.Name;
            headOf = HeadOf;
            Recording = loaded.Recording;
            Highlights = loaded.Highlights;
            Edit = new ReplayEdit(Recording.Duration, Highlights);
            Paths = loaded.Paths;
            try
            {
                foreach (ReplayActor actor in Recording.Actors) actor.Name = PlayerNames.Show(actor.Name);
                RecallLocalPlatform(Recording);
                puppets = BuildPuppets(Recording, cosmetics);
                Mixer = new ReplayMixer(Name, puppets);
                RigLerp = DefaultRigLerp;
                liveEnvironment = TimeManager.Capture();
            }
            catch
            {
                cosmetics.Dispose();
                mask.Dispose();
                throw;
            }
        }

        private static void RecallLocalPlatform(ReplayRecording recording)
        {
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local == null) return;
            string name = PlayerNames.Of(local);
            foreach (ReplayActor actor in recording.Actors)
                if (actor.IsLocal && actor.Platform == Platform.Unknown && actor.Name == name)
                    actor.Platform = RigPlatform.Resolve(local);
        }

        private static List<ReplayPuppet> BuildPuppets(ReplayRecording recording, CosmeticLibrary cosmetics)
        {
            var built = new List<ReplayPuppet>(recording.Actors.Count);
            try
            {
                foreach (ReplayActor actor in recording.Actors)
                {
                    RigAppearance? appearance = RigAppearance.Resolve(actor.Skeleton, actor.Color);
                    if (appearance == null)
                    {
                        Log.Warning($"Replay: {actor.Name}'s body could not be rebuilt and is skipped.");
                        continue;
                    }
                    built.Add(new ReplayPuppet(actor, appearance, cosmetics));
                }
            }
            catch
            {
                foreach (ReplayPuppet puppet in built) puppet.Dispose();
                throw;
            }
            return built;
        }

        internal bool Exporting => resume != null;

        internal void BeginExport(int actorId)
        {
            resume ??= (Cursor, Playing, Camera, spectated);
            for (int i = 0; i < puppets.Count; i++)
                if (puppets[i].Actor.Id == actorId) spectated = i;
            previewEnd = null;
            Playing = false;
        }

        internal void Present(float time, float step)
        {
            if (resume == null) return;
            Cursor = Mathf.Clamp(time, 0f, Recording.Duration);
            posedCursor = Cursor;
            mask.Enforce();
            foreach (ReplayPuppet puppet in puppets)
            {
                puppet.Pose(Cursor, step, RigLerp, true);
                puppet.UpdateVoice(Cursor, false, NormalSpeed);
                puppet.PlayHandTaps(Cursor - step, Cursor, true, false);
            }
            ApplyEnvironment();
        }

        internal void EndExport()
        {
            if (resume is not { } before) return;
            resume = null;
            (Cursor, Playing, Camera, spectated) = before;
        }

        internal void Tick(float deltaTime)
        {
            mask.Enforce();
            if (Exporting) return;
            if (Playing)
            {
                float next = Cursor + deltaTime * Speed;
                Playing = Edit.Advance(ref next, out int actor);
                Cursor = next;
                if (actor >= 0) FocusActor(actor);
                if (Cursor >= Recording.Duration)
                {
                    Cursor = Recording.Duration;
                    Playing = false;
                }
                if (previewEnd is float end && Cursor >= end)
                {
                    Cursor = end;
                    Playing = false;
                    previewEnd = null;
                }
            }
            float step = Cursor - posedCursor;
            posedCursor = Cursor;
            foreach (ReplayPuppet puppet in puppets)
            {
                puppet.Pose(Cursor, step, RigLerp, Playing);
                puppet.UpdateVoice(Cursor, Playing, Speed);
                puppet.PlayHandTaps(Cursor - step, Cursor, Playing);
            }
            Mixer.Tick(deltaTime, Ducker.ReplayGain);
            Paths.Tick();
            if (Camera == CameraMode.Path && !Paths.HasPath) Camera = CameraMode.Spectator;
            ApplyEnvironment();
            if (Spectated == null) SpectateNextVisible(1);
        }

        internal void Seek(float time)
        {
            previewEnd = null;
            Edit.Stop();
            Cursor = Mathf.Clamp(time, 0f, Recording.Duration);
        }

        internal void PlayReel()
        {
            if (!Edit.BeginReel(out float cursor, out int actor)) return;
            Cursor = cursor;
            FocusActor(actor);
            Playing = true;
        }

        internal void LoopSelection()
        {
            if (Edit.InReel) Edit.SelectShot();
            else Edit.BeginLoop();
            if (!Edit.Looping) return;
            Cursor = Edit.Start;
            Playing = true;
        }

        private void FocusActor(int actor)
        {
            for (int i = 0; i < puppets.Count; i++)
            {
                if (puppets[i].Actor.Id != actor) continue;
                spectated = i;
                return;
            }
        }

        internal void CycleSpeed()
        {
            int current = Array.IndexOf(Speeds, Speed);
            Speed = Speeds[(current + 1) % Speeds.Length];
        }

        internal void StepFrame(int direction)
        {
            Playing = false;
            float position = Cursor / ReplayRecording.SampleInterval;
            float frame = direction > 0 ? Mathf.Floor(position + FrameEpsilon) + 1f : Mathf.Ceil(position - FrameEpsilon) - 1f;
            Seek(frame * ReplayRecording.SampleInterval);
        }

        internal void TogglePlaying()
        {
            if (!Playing && Cursor >= Recording.Duration) Cursor = 0f;
            Playing = !Playing;
        }

        internal void JumpTo(ReplayHighlight highlight)
        {
            Seek(StartOf(highlight));
            FocusActor(highlight.ActorId);
        }

        internal void JumpToHighlight(int direction)
        {
            ReplayHighlight? target = direction > 0 ? NextHighlight() : PreviousHighlight();
            if (target is ReplayHighlight highlight) JumpTo(highlight);
        }

        private static float StartOf(ReplayHighlight highlight) => Mathf.Max(0f, highlight.Time - ReplayEdit.LeadIn);

        private ReplayHighlight? NextHighlight()
        {
            foreach (ReplayHighlight highlight in Highlights)
                if (StartOf(highlight) > Cursor + HighlightStep) return highlight;
            return null;
        }

        private ReplayHighlight? PreviousHighlight()
        {
            for (int i = Highlights.Count - 1; i >= 0; i--)
                if (StartOf(Highlights[i]) < Cursor - HighlightRepeatWindow) return Highlights[i];
            return null;
        }

        internal void AddKeyframe() => AddKeyframeAt(Cursor);

        internal void AddKeyframeAt(float time)
        {
            if (Camera != CameraMode.Path || !TryEvaluatePath(time, out CameraShot shot))
            {
                CameraWrapper? output = CameraManager.camera;
                if (output == null || !output.IsAlive) return;
                shot = new CameraShot(output.Transform.position.ToFloat3(), output.Transform.rotation.ToFloatQuaternion(), CameraManager.ShotFieldOfView);
            }
            Paths.Editor.Add(Paths.TrackTime(time), shot);
            Seek(time);
        }

        internal void ShowKeyframe(int id)
        {
            int index = IndexOfKeyframe(id);
            if (index < 0) return;
            Paths.Editor.Selection.Select(id);
            Playing = false;
            Seek(Paths.PlaybackTime(index));
            Camera = CameraMode.Path;
        }

        internal void StepKeyframe(int direction)
        {
            int count = Paths.Track.Keyframes.Count;
            int start = direction > 0 ? 0 : count - 1;
            for (int i = start; i >= 0 && i < count; i += direction)
            {
                if ((Paths.PlaybackTime(i) - Cursor) * direction <= FrameEpsilon) continue;
                ShowKeyframe(Paths.Track.Keyframes[i].Id);
                return;
            }
        }

        internal void PlayPath()
        {
            int count = Paths.Track.Keyframes.Count;
            if (count < 2) return;
            Seek(Paths.PlaybackTime(0));
            previewEnd = Paths.PlaybackTime(count - 1);
            Camera = CameraMode.Path;
            Playing = true;
        }

        internal void PreviewSegment()
        {
            IReadOnlyList<PathKeyframe> keyframes = Paths.Track.Keyframes;
            if (keyframes.Count < 2) return;
            int index = Paths.Editor.Selected is PathKeyframe selected ? IndexOfKeyframe(selected.Id) : LastKeyframeBy(Cursor);
            index = Mathf.Clamp(index, 0, keyframes.Count - 2);
            Seek(Paths.PlaybackTime(index));
            previewEnd = Paths.PlaybackTime(index + 1);
            Camera = CameraMode.Path;
            Playing = true;
        }

        private int IndexOfKeyframe(int id)
        {
            for (int i = 0; i < Paths.Track.Keyframes.Count; i++)
                if (Paths.Track.Keyframes[i].Id == id) return i;
            return -1;
        }

        private int LastKeyframeBy(float time)
        {
            int index = 0;
            while (index + 1 < Paths.Track.Keyframes.Count && Paths.PlaybackTime(index + 1) <= time + FrameEpsilon) index++;
            return index;
        }

        internal bool TryEvaluatePath(float time, out CameraShot shot) => Paths.TryEvaluate(time, headOf, out shot);

        internal Float3? HeadOf(int actorId, float time)
        {
            foreach (ReplayActor actor in Recording.Actors)
            {
                if (actor.Id != actorId) continue;
                if (!actor.TryFindSpan(time, ReplayRecording.SampleInterval, out int index, out float blend)) return null;
                ActorFrame from = actor.Frames[index];
                ActorFrame to = blend > 0f ? actor.Frames[index + 1] : from;
                Quaternion rotation = PackedRotation.Blend(from.Rotation, to.Rotation, blend);
                Vector3 eyes = Vector3.Lerp(from.EyePosition, to.EyePosition, blend) * Mathf.Lerp(from.Scale, to.Scale, blend);
                return (Vector3.Lerp(from.Position, to.Position, blend) + rotation * eyes).ToFloat3();
            }
            return null;
        }

        internal void Spectate(int index)
        {
            if (index < 0 || index >= puppets.Count) return;
            spectated = index;
            Camera = CameraMode.Spectator;
        }

        internal void SpectateLocal() => SpectateWhere(p => p.Actor.IsLocal);

        internal void SpectateOther(int otherIndex)
        {
            int seen = 0;
            SpectateWhere(p => p.IsOtherPresent && seen++ == otherIndex);
        }

        private void SpectateWhere(Func<ReplayPuppet, bool> match)
        {
            for (int i = 0; i < puppets.Count; i++)
            {
                if (!match(puppets[i])) continue;
                if (puppets[i].Visible) Spectate(i);
                return;
            }
        }

        internal void SpectateNext(int direction)
        {
            Camera = CameraMode.Spectator;
            SpectateNextVisible(direction);
        }

        private void SpectateNextVisible(int direction)
        {
            int count = puppets.Count;
            for (int step = 1; step <= count; step++)
            {
                int index = ((spectated + direction * step) % count + count) % count;
                if (!puppets[index].Visible) continue;
                spectated = index;
                return;
            }
        }

        internal bool IsSpectating(ReplayPuppet puppet) => Camera == CameraMode.Spectator && Spectated == puppet;

        private void ApplyEnvironment()
        {
            EnvironmentState? state = Recording.EnvironmentAt(Cursor);
            if (state is not EnvironmentState target) return;
            if (appliedEnvironment is EnvironmentState applied && applied.Equals(target)) return;
            appliedEnvironment = target;
            TimeManager.Apply(target.TimeIndex, target.Raining);
        }

        public void Dispose()
        {
            using (mask)
            {
                Mixer.Dispose();
                Paths.Dispose();
                foreach (ReplayPuppet puppet in puppets) puppet.Dispose();
                puppets.Clear();
                cosmetics.Dispose();
            }
            if (liveEnvironment != null) TimeManager.Restore(liveEnvironment);
        }
    }
}
