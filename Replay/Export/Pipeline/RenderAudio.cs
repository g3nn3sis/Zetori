// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Replay.Mixer;
using Zetori.Replay.Playback;
using Zetori.Replay.Voice;

namespace Zetori.Replay.Export.Pipeline
{
    internal static class RenderAudio
    {
        private static Func<AudioClip, float[], int, bool>? reader;

        internal static List<IMixClip> Gather(RenderJob job, ReplayRecording recording)
        {
            var clips = new List<IMixClip>();
            MixerState mixer = job.Audio.UseMixer ? job.Capture.Mixer() : new MixerState();
            var sounds = new Dictionary<AudioClip, float[]?>();
            foreach (ReplayActor actor in recording.Actors)
            {
                if (job.Audio.IncludeVoices) AddVoice(clips, actor, mixer);
                if (job.Audio.IncludeEffects) AddHandTaps(clips, actor, mixer.Gain(mixer.Effects), sounds);
            }
            return clips;
        }

        internal static Task Write(RenderClock clock, List<IMixClip> clips, string path, CancellationToken cancellation) =>
            Task.Run(() =>
            {
                var mixdown = new AudioMixdown(clock, clips);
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
            if (gain > 0f) clips.AddRange(VoiceClip.From(actor.Voice, gain));
        }

        private static void AddHandTaps(List<IMixClip> clips, ReplayActor actor, float gain, Dictionary<AudioClip, float[]?> sounds)
        {
            if (gain <= 0f) return;
            foreach (HandTap tap in actor.HandTaps)
            {
                AudioClip? sound = HandTapSounds.Resolve(tap);
                if (sound == null) continue;
                if (!sounds.TryGetValue(sound, out float[]? samples)) sounds[sound] = samples = Samples(sound);
                if (samples != null) clips.Add(new PcmClip(tap.Time, samples, sound.frequency, sound.channels, tap.Volume * gain));
            }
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
