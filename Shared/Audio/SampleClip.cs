// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Shared.Audio
{
    internal sealed class SampleClip
    {
        private AudioSource? source;
        private AudioClip? clip;

        internal void Load(AudioSource target, string name, float[] samples, int sampleRate, bool stream)
        {
            Release();
            var reader = new SampleReader(samples);
            clip = AudioClip.Create(name, samples.Length, 1, sampleRate, stream, reader.Read, reader.Seek);
            source = target;
            try { target.clip = clip; }
            catch
            {
                Release();
                throw;
            }
        }

        internal void Release()
        {
            if (clip != null)
            {
                if (source != null && source.clip == clip)
                {
                    source.Stop();
                    source.clip = null;
                }
                UnityEngine.Object.Destroy(clip);
            }
            source = null;
            clip = null;
        }
    }
}
