// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;

namespace Zetori.Mic
{
    internal sealed class MicMonitor
    {
        private const string ClipName = "Zetori Mic Audio";
        private const string PlaybackLogKey = "mic-monitor";

        private readonly GameObject owner;
        private AudioSource? source;
        private AudioClip? clip;

        internal MicMonitor(GameObject owner) => this.owner = owner;

        internal void Play(float[] samples, int sampleRate, float volume, bool audible, bool looping)
        {
            Stop();
            try
            {
                clip = CreateClip(samples, sampleRate);
                AudioSource output = Source();
                output.clip = clip;
                Apply(volume, audible, looping);
                output.Play();
            }
            catch (Exception e) { Log.ExceptionOnce(PlaybackLogKey, e, "Playing the mic audio locally failed"); }
        }

        internal void Apply(float volume, bool audible, bool looping)
        {
            if (source == null) return;
            source.volume = volume;
            source.mute = !audible;
            source.loop = looping;
        }

        internal void Stop()
        {
            if (clip == null) return;
            if (source != null)
            {
                source.Stop();
                source.clip = null;
            }
            UnityEngine.Object.Destroy(clip);
            clip = null;
        }

        private static AudioClip CreateClip(float[] samples, int sampleRate)
        {
            int position = 0;
            return AudioClip.Create(
                ClipName, samples.Length, 1, sampleRate, false,
                data =>
                {
                    int count = Mathf.Clamp(samples.Length - position, 0, data.Length);
                    Array.Copy(samples, position, data, 0, count);
                    Array.Clear(data, count, data.Length - count);
                    position += count;
                },
                newPosition => position = newPosition);
        }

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
