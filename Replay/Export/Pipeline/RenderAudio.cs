// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Player;
using Zetori.Replay.Export.Spatial;
using Zetori.Replay.Mixer;
using Zetori.Replay.Playback;
using Zetori.Replay.Voice;
using Zetori.Shared.Geometry;

namespace Zetori.Replay.Export.Pipeline
{
    internal static class RenderAudio
    {
        private const float HandNear = 1f;
        private const int CurveSamples = 64;

        private static Func<AudioClip, float[], int, bool>? reader;

        internal static List<IMixClip> Gather(RenderJob job, ReplayRecording recording)
        {
            var clips = new List<IMixClip>();
            MixerState mixer = job.Audio.UseMixer ? job.Capture.Mixer() : new MixerState();
            var sounds = new Dictionary<AudioClip, float[]?>();
            AudioFalloff taps = HandFalloff();
            foreach (ReplayActor actor in recording.Actors)
            {
                if (job.Audio.IncludeVoices) AddVoice(clips, actor, mixer);
                if (job.Audio.IncludeEffects) AddHandTaps(clips, actor, mixer.Gain(mixer.Effects), sounds, taps);
            }
            return clips;
        }

        internal static Task Write(RenderClock clock, List<IMixClip> clips, ListenerTrack listener, string path, CancellationToken cancellation) =>
            Task.Run(() =>
            {
                var mixdown = new AudioMixdown(clock, clips, listener: listener);
                using var stream = new FileStream(path, FileMode.Create, FileAccess.Write);
                mixdown.WriteWav(stream, cancellation);
            }, cancellation);

        private static void AddVoice(List<IMixClip> clips, ReplayActor actor, MixerState mixer)
        {
            if (actor.Voice.Segments.Count == 0) return;
            float peak = 0f;
            if (mixer.Normalise)
                foreach (VoiceSegment segment in actor.Voice.Segments) peak = Math.Max(peak, segment.Peak());
            float gain = mixer.PlayerGain(actor.Id, peak);
            if (gain <= 0f) return;
            var head = new AudioEmitter(Trace(actor, frame => frame.EyePosition), AudioFalloff.Voice);
            clips.AddRange(VoiceClip.From(actor.Voice, gain, head));
        }

        private static void AddHandTaps(List<IMixClip> clips, ReplayActor actor, float gain, Dictionary<AudioClip, float[]?> sounds, AudioFalloff falloff)
        {
            if (gain <= 0f || actor.HandTaps.Count == 0) return;
            var left = new AudioEmitter(TraceHand(actor, LimbSample.LeftHand), falloff);
            var right = new AudioEmitter(TraceHand(actor, LimbSample.RightHand), falloff);
            foreach (HandTap tap in actor.HandTaps)
            {
                AudioClip? sound = HandTapSounds.Resolve(tap);
                if (sound == null) continue;
                if (!sounds.TryGetValue(sound, out float[]? samples)) sounds[sound] = samples = Samples(sound);
                if (samples != null) clips.Add(new PcmClip(tap.Time, samples, sound.frequency, sound.channels, tap.Volume * gain, tap.IsLeftHand ? left : right));
            }
        }

        private static MotionTrack TraceHand(ReplayActor actor, int limb) =>
            Trace(actor, frame => LimbSample.Raw(frame.Limbs[limb], frame.Limbs[limb], 0f).position);

        private static MotionTrack Trace(ReplayActor actor, Func<ActorFrame, Vector3> local)
        {
            var path = new MotionTrack();
            foreach (ActorFrame frame in actor.Frames)
                path.Add(frame.Time, (frame.Position + frame.Rotation.Unpack() * (local(frame) * frame.Scale)).ToFloat3());
            return path;
        }

        private static AudioFalloff HandFalloff()
        {
            VRRig? rig = NetworkedPlayerManager.LocalRig;
            AudioSource? hand = rig != null ? rig.leftHandPlayer : null;
            if (hand == null) return AudioFalloff.Inverse(HandTapSounds.SpatialBlend, HandNear);
            return hand.rolloffMode switch
            {
                AudioRolloffMode.Linear => AudioFalloff.Linear(HandTapSounds.SpatialBlend, hand.minDistance, hand.maxDistance),
                AudioRolloffMode.Custom => Traced(hand.GetCustomCurve(AudioSourceCurveType.CustomRolloff), hand.maxDistance),
                _ => AudioFalloff.Inverse(HandTapSounds.SpatialBlend, hand.minDistance)
            };
        }

        private static AudioFalloff Traced(AnimationCurve curve, float far)
        {
            var distances = new float[CurveSamples];
            var gains = new float[CurveSamples];
            for (int i = 0; i < CurveSamples; i++)
            {
                float share = i / (float)(CurveSamples - 1);
                distances[i] = far * share * share;
                gains[i] = curve.Evaluate(share * share);
            }
            return AudioFalloff.Sampled(HandTapSounds.SpatialBlend, distances, gains);
        }

        private static float[]? Samples(AudioClip sound)
        {
            var samples = new float[sound.samples * sound.channels];
            if (samples.Length > 0 && Read(sound, samples)) return samples;
            Log.Warning($"The sound '{sound.name}' cannot be read, so the render leaves it out.");
            return null;
        }

        private static bool Read(AudioClip sound, float[] samples)
        {
            reader ??= (Func<AudioClip, float[], int, bool>)Delegate.CreateDelegate(
                typeof(Func<AudioClip, float[], int, bool>),
                typeof(AudioClip).GetMethod(nameof(AudioClip.GetData), new[] { typeof(float[]), typeof(int) })!);
            return reader(sound, samples, 0);
        }
    }
}
