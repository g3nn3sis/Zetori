// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Shared.Audio;

namespace Zetori.UI.Sounds
{
    internal sealed class InteractionSounds : ObjectComponent
    {
        private const float MinimumInterval = 0.035f;

        private static InteractionSounds? instance;
        private readonly AudioClip?[] clips = new AudioClip?[Enum.GetValues(typeof(InteractionCue)).Length];
        private AudioSource? source;
        private float nextTap;

        protected override void Awake()
        {
            base.Awake();
            try
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.loop = false;
                foreach (InteractionCue cue in Enum.GetValues(typeof(InteractionCue)))
                {
                    float[] samples = InteractionTone.Create(cue);
                    var reader = new SampleReader(samples);
                    clips[(int)cue] = AudioClip.Create($"Zetori {cue}", samples.Length, 1, InteractionTone.SampleRate, false, reader.Read, reader.Seek);
                }
                instance = this;
            }
            catch (Exception e)
            {
                Log.ExceptionOnce("interaction-audio-init", e, "Preparing interface sounds failed");
            }
        }

        internal static void Play(InteractionCue cue)
        {
            if (!CasterConfig.InteractionSoundsEnabled.Value) return;
            InteractionSounds? player = instance;
            if (player == null || !player.isActiveAndEnabled || player.source == null) return;
            float volume = CasterConfig.InteractionVolume.Value;
            AudioClip? clip = player.clips[(int)cue];
            if (volume <= 0f || clip == null) return;
            float now = Time.unscaledTime;
            if (cue == InteractionCue.Tap && now < player.nextTap) return;
            player.nextTap = now + MinimumInterval;
            try { player.source.PlayOneShot(clip, volume); }
            catch (Exception e) { Log.ExceptionOnce("interaction-audio-play", e, "Playing an interface sound failed"); }
        }

        protected override void OnShutdown()
        {
            if (instance == this) instance = null;
            if (source != null)
            {
                source.Stop();
                Destroy(source);
            }
            foreach (AudioClip? clip in clips)
                if (clip != null) Destroy(clip);
        }
    }
}
