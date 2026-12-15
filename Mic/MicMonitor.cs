// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Audio;
using Zetori.Base;

namespace Zetori.Mic
{
    internal sealed class MicMonitor
    {
        private const string ClipName = "Zetori Mic Audio";
        private const string PlaybackLogKey = "mic-monitor";

        private readonly GameObject owner;
        private AudioSource? source;
        private readonly SampleClip clip = new SampleClip();

        internal MicMonitor(GameObject owner) => this.owner = owner;

        internal void Play(float[] samples, int sampleRate, float volume, bool audible, bool looping)
        {
            try
            {
                AudioSource output = Source();
                clip.Load(output, ClipName, samples, sampleRate, stream: true);
                Apply(volume, audible, looping);
                output.Play();
            }
            catch (Exception e)
            {
                Stop();
                Log.ExceptionOnce(PlaybackLogKey, e, "Playing the mic audio locally failed");
            }
        }

        internal void Apply(float volume, bool audible, bool looping)
        {
            if (source == null) return;
            source.volume = volume;
            source.mute = !audible;
            source.loop = looping;
        }

        internal void Stop() => clip.Release();

        private AudioSource Source()
        {
            if (source != null) return source;
            AudioSource created = owner.AddComponent<AudioSource>();
            created.playOnAwake = false;
            created.spatialBlend = 0f;
            source = created;
            return created;
        }
    }
}
