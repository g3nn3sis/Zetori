// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Cheats.Signals;
using Zetori.GameCamera.Modes;
using Zetori.Player;
using Zetori.Player.Rig;
using Zetori.Replay.Cosmetics;
using Zetori.Replay.Storage;
using Zetori.Replay.Voice;
using Zetori.World;
using Photon.Voice;
using UnityEngine;

namespace Zetori.Replay.Recording
{
    internal sealed class ReplayRecorder
    {
        internal const float MaxDuration = 60f * 60f;
        private const string LocalKey = "local";

        private sealed class Binding
        {
            internal VRRig Rig = null!;
            internal Transform[] Joints = Array.Empty<Transform>();
            internal Vector3[] JointPositions = Array.Empty<Vector3>();
            internal Quaternion[] JointRotations = Array.Empty<Quaternion>();
            internal float[] JointScales = Array.Empty<float>();
            internal ReplayActor Actor = null!;
            internal CosmeticCapture Cosmetics = null!;
            internal VoiceTap? Tap;
            internal LocalVoiceTap? LocalTap;
            internal bool Tagged;
            internal bool PlatformConfirmed;
            internal RecordedSignal Signals;
        }

        private readonly ReplayRecording recording = new ReplayRecording();
        private readonly Dictionary<string, Binding> bindings = new Dictionary<string, Binding>();
        private readonly Dictionary<string, int> actorIds = new Dictionary<string, int>();
        private readonly HashSet<string> seen = new HashSet<string>();
        private readonly List<string> departed = new List<string>();
        private readonly float startTime = Time.unscaledTime;
        private float[] voiceBuffer = Array.Empty<float>();
        private float nextSample;
        private int markers;
        private EnvironmentState? lastEnvironment;

        internal float Elapsed => Time.unscaledTime - startTime;
        internal bool Full => Elapsed >= MaxDuration;

        internal void Tick()
        {
            DrainVoices();
            float now = Elapsed;
            if (now < nextSample) return;
            nextSample = Mathf.Max(nextSample + ReplayRecording.SampleInterval, now);
            SampleEnvironment(now);
            SampleRigs(now);
        }

        internal void RecordHandTap(VRRig rig, bool isLeftHand, int surface, float volume, bool isDownTap, bool overridesSound, string overrideClip)
        {
            string? key = KeyOf(rig);
            if (key == null || !bindings.TryGetValue(key, out Binding binding) || binding.Rig != rig) return;
            binding.Actor.HandTaps.Add(new HandTap(Elapsed, isLeftHand, surface, volume, isDownTap, overridesSound, overrideClip));
        }

        internal ReplayRecording Snapshot(float seconds)
        {
            DrainVoices();
            float now = Elapsed;
            return recording.Slice(Mathf.Max(0f, now - seconds), now);
        }

        internal void ForgetOlderThan(float seconds) => recording.ForgetBefore(Elapsed - seconds);

        internal int Mark()
        {
            markers++;
            recording.Events.Add(new ReplayEvent(Elapsed, ReplayEventKind.Marker, -1, markers));
            return markers;
        }

        internal void Record(ReplayEventKind kind, int value) => recording.Events.Add(new ReplayEvent(Elapsed, kind, -1, value));

        internal ReplayRecording Finish()
        {
            DrainVoices();
            float now = Elapsed;
            foreach (string key in bindings.Keys.ToArray()) Release(key, now, announce: false);
            recording.Duration = now;
            return recording;
        }

        private void SampleEnvironment(float now)
        {
            if (!TimeManager.TryReadEnvironment(out int timeIndex, out bool raining)) return;
            var state = new EnvironmentState(timeIndex, raining);
            if (lastEnvironment is EnvironmentState last)
            {
                if (last.Equals(state)) return;
                if (last.TimeIndex != state.TimeIndex) recording.Events.Add(new ReplayEvent(now, ReplayEventKind.TimeOfDay, -1, state.TimeIndex));
                if (last.Raining != state.Raining) recording.Events.Add(new ReplayEvent(now, ReplayEventKind.Rain, -1, state.Raining ? 1 : 0));
            }
            lastEnvironment = state;
            recording.Environment.Add((now, state));
        }

        private void SampleRigs(float now)
        {
            seen.Clear();
            foreach (VRRig rig in VRRigCache.ActiveRigs)
            {
                if (rig == null) continue;
                string? key = KeyOf(rig);
                if (key == null || !seen.Add(key)) continue;
                try
                {
                    Binding? binding = Bind(rig, key, now);
                    if (binding != null) Capture(binding, now);
                }
                catch (Exception e) { Log.ExceptionOnce($"replay-record-{key}", e, "Recording a player failed"); }
            }
            departed.Clear();
            foreach (string key in bindings.Keys)
                if (!seen.Contains(key)) departed.Add(key);
            foreach (string key in departed) Release(key, now, announce: true);
        }

        private static string? KeyOf(VRRig rig) => rig.isOfflineVRRig ? LocalKey : PlayerKey.Of(rig);

        private Binding? Bind(VRRig rig, string key, float now)
        {
            if (bindings.TryGetValue(key, out Binding existing))
            {
                if (existing.Rig == rig) return existing;
                Release(key, now, announce: false);
            }
            AudioSource? voice = rig.isOfflineVRRig ? null : RigAppearance.VoiceOf(rig);
            if (!RigSkeleton.TryCapture(rig, voice, out RigSkeleton? skeleton, out Transform[] joints))
            {
                Log.WarningOnce($"replay-skeleton-{key}", "A player's body could not be read for the replay; they are skipped.");
                return null;
            }
            ReplayActor actor = ActorFor(key, rig, skeleton!, joints, now);
            var binding = new Binding
            {
                Rig = rig,
                Joints = joints,
                JointPositions = new Vector3[joints.Length],
                JointRotations = new Quaternion[joints.Length],
                JointScales = new float[joints.Length],
                Actor = actor,
                Cosmetics = new CosmeticCapture(rig, actor, joints),
                Tap = voice != null ? VoiceTap.Attach(voice) : null,
                Tagged = RigTagState.Of(rig) != ReplayTagState.None,
                Signals = RecordedSignals.Of(CheatSignals.For(rig)),
            };
            bindings[key] = binding;
            return binding;
        }

        private ReplayActor ActorFor(string key, VRRig rig, RigSkeleton skeleton, Transform[] joints, float now)
        {
            if (actorIds.TryGetValue(key, out int id) && recording.Actors[id].Skeleton.Matches(joints))
            {
                ReplayActor returning = recording.Actors[id];
                if (returning.Frames.Count == 0 || now - returning.Frames[returning.Frames.Count - 1].Time > ReplayRecording.SampleInterval * 2f)
                    recording.Events.Add(new ReplayEvent(now, ReplayEventKind.Joined, id));
                return returning;
            }
            id = recording.Actors.Count;
            string name = rig.Creator?.NickName ?? rig.playerNameVisible ?? "Player";
            var actor = new ReplayActor(id, name, rig.playerColor, skeleton, key == LocalKey);
            recording.Actors.Add(actor);
            actorIds[key] = id;
            recording.Events.Add(new ReplayEvent(now, ReplayEventKind.Joined, id));
            return actor;
        }

        private void Capture(Binding binding, float now)
        {
            VRRig rig = binding.Rig;
            RigSkeleton skeleton = binding.Actor.Skeleton;
            Transform root = rig.transform;
            Vector3 rootPosition = root.position;
            Quaternion rootRotation = root.rotation;
            float rootScale = root.lossyScale.x;
            Quaternion inverseRoot = Quaternion.Inverse(rootRotation);
            Pose eyes = HeadView.Eyes(rig);
            CosmeticPose[] cosmetics = CaptureCosmetics(binding);
            int skin = CaptureSkin(binding);
            var frame = new ActorFrame
            {
                Time = now,
                Position = rootPosition,
                Rotation = new PackedRotation(rootRotation),
                RawPosition = rig.isOfflineVRRig ? rootPosition : rig.syncPos,
                RawRotation = new PackedRotation(rig.isOfflineVRRig ? rootRotation : rig.syncRotation),
                Limbs = new[]
                {
                    CaptureLimb(rig.head, rig.isOfflineVRRig, root, inverseRoot),
                    CaptureLimb(rig.leftHand, rig.isOfflineVRRig, root, inverseRoot),
                    CaptureLimb(rig.rightHand, rig.isOfflineVRRig, root, inverseRoot),
                },
                Scale = rootScale,
                EyePosition = root.InverseTransformPoint(eyes.position),
                EyeRotation = new PackedRotation(inverseRoot * eyes.rotation),
                Joints = new PackedRotation[skeleton.JointCount],
                JointPositions = new PackedPosition[skeleton.JointCount],
                JointScales = new ushort[skeleton.JointCount],
                Material = rig.setMatIndex,
                Fps = Mathf.RoundToInt(NetworkedPlayerManager.GetFPS(rig)),
                Tag = RigTagState.Of(rig),
                Cosmetics = cosmetics,
                Skin = skin,
            };
            CaptureJoints(binding, skeleton, root, rootRotation, rootScale, frame);
            binding.Actor.Frames.Add(frame);
            CapturePlatform(binding);
            DetectTag(binding, frame.Tag, now);
            DetectSignals(binding, now);
        }

        private static void CaptureJoints(Binding binding, RigSkeleton skeleton, Transform root, Quaternion rootRotation, float rootScale, in ActorFrame frame)
        {
            Transform[] joints = binding.Joints;
            Vector3[] positions = binding.JointPositions;
            Quaternion[] rotations = binding.JointRotations;
            float[] scales = binding.JointScales;
            for (int i = 0; i < skeleton.JointCount; i++)
            {
                positions[i] = joints[i].position;
                rotations[i] = joints[i].rotation;
                scales[i] = joints[i].lossyScale.x;
            }
            for (int i = 0; i < skeleton.JointCount; i++)
            {
                int parent = skeleton.Parents[i];
                bool rooted = parent == RigSkeleton.RootParent;
                Transform parentTransform = skeleton.ParentOf(joints, root, i);
                Quaternion parentRotation = rooted ? rootRotation : rotations[parent];
                float parentScale = rooted ? rootScale : scales[parent];
                frame.Joints[i] = new PackedRotation(Quaternion.Inverse(parentRotation) * rotations[i]);
                frame.JointPositions[i] = new PackedPosition(parentTransform.InverseTransformPoint(positions[i]));
                frame.JointScales[i] = Mathf.FloatToHalf(RigSkeleton.RelativeScale(scales[i], parentScale));
            }
        }

        private static void CapturePlatform(Binding binding)
        {
            if (binding.PlatformConfirmed) return;
            if (NetworkedPlayerManager.TryGetKnownPlatform(binding.Rig, out int known))
            {
                binding.Actor.Platform = known;
                binding.PlatformConfirmed = true;
                return;
            }
            NetworkedPlayerManager.GetPlatform(binding.Rig);
        }

        private static CosmeticPose[] CaptureCosmetics(Binding binding)
        {
            try { return binding.Cosmetics.Capture(); }
            catch (Exception e)
            {
                Log.ExceptionOnce($"replay-cosmetics-{binding.Actor.Id}", e, "Recording a player's cosmetics failed");
                return Array.Empty<CosmeticPose>();
            }
        }

        private static int CaptureSkin(Binding binding)
        {
            try { return binding.Cosmetics.CaptureSkin(); }
            catch (Exception e)
            {
                Log.ExceptionOnce($"replay-skin-{binding.Actor.Id}", e, "Recording a player's skin failed");
                return RecordedSkin.None;
            }
        }

        private static LimbSample CaptureLimb(VRMap? map, bool local, Transform root, Quaternion inverseRoot)
        {
            Transform? target = map?.rigTarget;
            if (map == null || target == null) return new LimbSample(Vector3.zero, Quaternion.identity, Vector3.zero, Quaternion.identity);
            Vector3 shownPosition = root.InverseTransformPoint(target.position);
            Quaternion shownRotation = inverseRoot * target.rotation;
            if (local) return new LimbSample(shownPosition, shownRotation, shownPosition, shownRotation);
            Transform parent = target.parent != null ? target.parent : root;
            return new LimbSample(
                root.InverseTransformPoint(parent.TransformPoint(map.syncPos)),
                inverseRoot * parent.rotation * map.syncRotation,
                shownPosition,
                shownRotation);
        }

        private void DetectTag(Binding binding, ReplayTagState state, float now)
        {
            bool tagged = state != ReplayTagState.None;
            if (tagged && !binding.Tagged) recording.Events.Add(new ReplayEvent(now, ReplayEventKind.Tagged, binding.Actor.Id));
            binding.Tagged = tagged;
        }

        private void DetectSignals(Binding binding, float now)
        {
            RecordedSignal signals = RecordedSignals.Of(CheatSignals.For(binding.Rig));
            RecordedSignal raised = signals & ~binding.Signals;
            binding.Signals |= signals;
            if (raised != RecordedSignal.None) recording.Events.Add(new ReplayEvent(now, ReplayEventKind.Signal, binding.Actor.Id, (int)raised));
        }

        private void DrainVoices()
        {
            float now = Elapsed;
            int sampleRate = AudioSettings.outputSampleRate;
            foreach (Binding binding in bindings.Values)
            {
                if (binding.Tap != null)
                {
                    int count = binding.Tap.Drain(ref voiceBuffer);
                    binding.Actor.Voice.Append(now, voiceBuffer, count, sampleRate);
                }
                if (binding.Rig.isOfflineVRRig) DrainLocalVoice(binding, now);
                DrainCosmeticSounds(binding, now, sampleRate);
            }
        }

        private void DrainLocalVoice(Binding binding, float now)
        {
            try
            {
                LocalVoice? current = LocalVoiceTap.CurrentVoice();
                if (binding.LocalTap != null && !binding.LocalTap.IsAttachedTo(current))
                {
                    FlushLocalVoice(binding, now);
                    binding.LocalTap.Detach();
                    binding.LocalTap = null;
                    binding.Actor.Voice.Close();
                }
                binding.LocalTap ??= LocalVoiceTap.AttachTo(current);
                FlushLocalVoice(binding, now);
            }
            catch (Exception e) { Log.ExceptionOnce("replay-local-voice", e, "Recording the local microphone failed"); }
        }

        private void FlushLocalVoice(Binding binding, float now)
        {
            if (binding.LocalTap == null) return;
            int count = binding.LocalTap.Drain(ref voiceBuffer);
            binding.Actor.Voice.Append(now, voiceBuffer, count, binding.LocalTap.SampleRate);
        }

        private void DrainCosmeticSounds(Binding binding, float now, int sampleRate)
        {
            try { binding.Cosmetics.Drain(now, ref voiceBuffer, sampleRate); }
            catch (Exception e) { Log.ExceptionOnce($"replay-cosmetic-sound-{binding.Actor.Id}", e, "Recording a player's cosmetic sounds failed"); }
        }

        private static void SettlePlatform(Binding binding)
        {
            if (binding.PlatformConfirmed || binding.Actor.Platform != 0) return;
            binding.Actor.Platform = NetworkedPlayerManager.GetPlatform(binding.Rig);
        }

        private void Release(string key, float now, bool announce)
        {
            if (!bindings.TryGetValue(key, out Binding binding)) return;
            bindings.Remove(key);
            binding.Actor.Voice.Close();
            SettlePlatform(binding);
            if (binding.Tap != null) UnityEngine.Object.Destroy(binding.Tap);
            binding.LocalTap?.Detach();
            binding.Cosmetics.Dispose();
            if (announce) recording.Events.Add(new ReplayEvent(now, ReplayEventKind.Left, binding.Actor.Id));
        }
    }
}
