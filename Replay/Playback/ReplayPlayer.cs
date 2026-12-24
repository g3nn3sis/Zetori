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
        private int spectated;
        private float posedCursor;

        internal string Name { get; }
        internal ReplayRecording Recording { get; }
        internal IReadOnlyList<ReplayHighlight> Highlights { get; }
        internal CameraPath Path { get; }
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
            Recording = loaded.Recording;
            Highlights = loaded.Highlights;
            Edit = new ReplayEdit(Recording.Duration, Highlights);
            Path = loaded.Path;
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

        internal void Tick(float deltaTime)
        {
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
            }
            mask.Enforce();
            float step = Cursor - posedCursor;
            posedCursor = Cursor;
            foreach (ReplayPuppet puppet in puppets)
            {
                puppet.Pose(Cursor, step, RigLerp, Playing);
                puppet.UpdateVoice(Cursor, Playing, Speed);
                puppet.PlayHandTaps(Cursor - step, Cursor, Playing);
            }
            Mixer.Tick(deltaTime, Ducker.ReplayGain);
            ApplyEnvironment();
            if (Spectated == null) SpectateNextVisible(1);
        }

        internal void Seek(float time)
        {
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

        internal void AddKeyframe()
        {
            CameraWrapper? output = CameraManager.camera;
            if (output == null || !output.IsAlive) return;
            Path.Add(new CameraKeyframe(Cursor, output.Transform.position, output.Transform.rotation, CameraManager.ShotFieldOfView));
            CameraPathFile.Save(Name, Path);
        }

        internal void RemoveKeyframe(int index)
        {
            Path.RemoveAt(index);
            CameraPathFile.Save(Name, Path);
            if (Path.IsEmpty && Camera == CameraMode.Path) Camera = CameraMode.Spectator;
        }

        internal void ClearPath()
        {
            Path.Clear();
            CameraPathFile.Save(Name, Path);
            if (Camera == CameraMode.Path) Camera = CameraMode.Spectator;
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
            Mixer.Dispose();
            foreach (ReplayPuppet puppet in puppets) puppet.Dispose();
            puppets.Clear();
            cosmetics.Dispose();
            mask.Dispose();
            if (liveEnvironment != null) TimeManager.Restore(liveEnvironment);
        }
    }
}
