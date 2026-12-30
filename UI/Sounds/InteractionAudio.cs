// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Assets;
using Object = UnityEngine.Object;

namespace Zetori.UI.Sounds
{
    internal sealed class InteractionAudio : IDisposable
    {
        private const float MinimumInterval = 0.035f;

        private readonly AudioClip?[] clips = new AudioClip?[Enum.GetValues(typeof(InteractionCue)).Length];
        private readonly AudioSource source;
        private float nextTap;
        private bool disposed;

        public InteractionAudio(GameObject owner)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            source = owner.AddComponent<AudioSource>();
            try
            {
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.loop = false;
                foreach (InteractionCue cue in Enum.GetValues(typeof(InteractionCue))) clips[(int)cue] =
                    AudioClipSamples.Create($"Zetori {cue}", InteractionTone.Create(cue), InteractionTone.SampleRate);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public float Volume { get; set; } = 1f;

        public void Click(bool alternate) => Play(alternate ? InteractionCue.Alternate : InteractionCue.Tap);

        public void Play(InteractionCue cue)
        {
            if (disposed || source == null || !(Volume > 0f)) return;
            float now = Time.unscaledTime;
            if (cue == InteractionCue.Tap && now < nextTap) return;
            nextTap = now + MinimumInterval;
            source.PlayOneShot(clips[(int)cue]!, Mathf.Clamp01(Volume));
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (source != null)
            {
                source.Stop();
                Object.Destroy(source);
            }
            foreach (AudioClip? clip in clips)
                if (clip != null) Object.Destroy(clip);
        }
    }
}
