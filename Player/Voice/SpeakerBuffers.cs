// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Photon.Voice.Unity;
using UnityEngine;
using Zetori.Replay;
using Zetori.Shared.Assets;
using Zetori.Shared.Audio;

namespace Zetori.Player.Voice
{
    internal sealed class SpeakerBuffers
    {
        private const int OutputSamples = 8192;
        private const int BlocksPerSecond = 25;
        private const float QuietestPeak = 0.003f;

        private readonly float[] output = new float[OutputSamples];
        private float[] buffer = Array.Empty<float>();

        internal string Describe() => string.Join("; ", VRRigCache.ActiveRigs
            .Where(rig => rig != null && !rig.isOfflineVRRig)
            .Select(rig => RigAppearance.VoiceOf(rig))
            .Where(voice => voice != null && voice.clip != null)
            .Select(voice => Describe(voice!)));

        private string Describe(AudioSource voice)
        {
            voice.GetOutputData(output, 0);
            (int frames, float loudest) = voice.TryGetComponent(out Speaker speaker) ? VoiceFeed.Of(speaker).Total() : (0, 0f);
            (float peak, int loud, int blocks) = Measure(voice.clip);
            return $"{frames} frames decoded up to {Show(loudest)}, buffer {voice.clip.length.ToString("0.0", CultureInfo.InvariantCulture)} s with {loud}/{blocks} loud up to {Show(peak)}, "
                + $"playing {Show(SampleLevels.Peak(output, 0, output.Length))}, pitch {voice.pitch.ToString("0.00", CultureInfo.InvariantCulture)}, "
                + $"{(voice.spatialize ? "spatialized" : "plain")} with {string.Join("+", voice.GetComponents<Component>().Select(part => part.GetType().Name))}";
        }

        private (float Peak, int Loud, int Blocks) Measure(AudioClip clip)
        {
            int length = clip.samples * clip.channels;
            if (buffer.Length != length) buffer = new float[length];
            AudioClipSamples.TryRead(clip, buffer);
            int block = Math.Max(1, clip.frequency * clip.channels / BlocksPerSecond);
            float peak = 0f;
            int loud = 0;
            int blocks = 0;
            for (int start = 0; start < length; start += block, blocks++)
            {
                float level = SampleLevels.Peak(buffer, start, block);
                peak = Math.Max(peak, level);
                if (level >= QuietestPeak) loud++;
            }
            return (peak, loud, blocks);
        }

        private static string Show(float level) => level.ToString("0.000", CultureInfo.InvariantCulture);
    }
}
