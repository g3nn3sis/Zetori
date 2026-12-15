// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Voice;

namespace Zetori.Replay.Voice
{
    internal sealed class VoiceTap : MonoBehaviour
    {
        private VoiceBuffer? buffer;
        private VoiceGain? precedingGain;

        internal static VoiceTap Attach(AudioSource voice)
        {
            VoiceGain? gain = voice.GetComponent<VoiceGain>();
            var tap = voice.gameObject.AddComponent<VoiceTap>();
            tap.precedingGain = gain != null ? gain : null;
            return tap;
        }

        internal void Awake() => buffer = new VoiceBuffer(AudioSettings.outputSampleRate);

        internal void OnAudioFilterRead(float[] data, int channels)
        {
            float gain = precedingGain?.Gain ?? 1f;
            buffer?.CaptureInterleaved(data, channels, gain > 0f ? 1f / gain : 1f);
        }

        internal int Drain(ref float[] into) => buffer?.Drain(ref into) ?? 0;
    }
}
