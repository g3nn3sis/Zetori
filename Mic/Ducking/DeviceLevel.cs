// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Assets;
using Zetori.Shared.Audio;

namespace Zetori.Mic.Ducking
{
    internal sealed class DeviceLevel
    {
        private const int SampleRate = 16000;
        private const int ClipSeconds = 1;
        private const int WindowSamples = 800;
        private const float RetrySeconds = 2f;

        private readonly float[] window = new float[WindowSamples];
        private AudioClip? clip;
        private string? device;
        private float retryAt;

        internal float ReadPeak(string name)
        {
            if ((device != name || clip == null || !Microphone.IsRecording(name)) && !Start(name)) return 0f;
            int offset = (Microphone.GetPosition(name) - WindowSamples + clip!.samples) % clip.samples;
            return AudioClipSamples.TryRead(clip, window, offset) ? SampleLevels.Peak(window, 0, window.Length) : 0f;
        }

        internal void Stop()
        {
            if (device != null) Microphone.End(device);
            if (clip != null) UnityEngine.Object.Destroy(clip);
            clip = null;
            device = null;
        }

        private bool Start(string name)
        {
            if (Time.unscaledTime < retryAt) return false;
            retryAt = Time.unscaledTime + RetrySeconds;
            Stop();
            if (Array.IndexOf(Microphone.devices, name) < 0 || Microphone.IsRecording(name)) return false;
            clip = Microphone.Start(name, true, ClipSeconds, SampleRate);
            if (clip == null) return false;
            device = name;
            return true;
        }
    }
}
