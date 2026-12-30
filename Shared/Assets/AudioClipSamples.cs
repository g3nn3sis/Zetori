// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Shared.Assets
{
    internal static class AudioClipSamples
    {
        private static readonly Func<AudioClip, float[], int, bool> ReadClip = (Func<AudioClip, float[], int, bool>)Delegate.CreateDelegate(
            typeof(Func<AudioClip, float[], int, bool>),
            typeof(AudioClip).GetMethod(nameof(AudioClip.GetData), new[] { typeof(float[]), typeof(int) }));

        private static readonly Func<AudioClip, float[], int, bool> WriteClip = (Func<AudioClip, float[], int, bool>)Delegate.CreateDelegate(
            typeof(Func<AudioClip, float[], int, bool>),
            typeof(AudioClip).GetMethod(nameof(AudioClip.SetData), new[] { typeof(float[]), typeof(int) }));

        internal static AudioClip Create(string name, float[] mono, int sampleRate)
        {
            AudioClip clip = AudioClip.Create(name, mono.Length, 1, sampleRate, false);
            WriteClip(clip, mono, 0);
            return clip;
        }

        internal static bool TryRead(AudioClip clip, float[] samples, int offset = 0) => ReadClip(clip, samples, offset);
    }
}
