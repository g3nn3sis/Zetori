// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using UnityEngine;
using Zetori.Shared.Audio;

namespace Zetori.Player.Voice
{
    internal sealed class AudibleSources
    {
        private const int SampleCount = 8192;
        private const float QuietestPeak = 0.003f;
        private const int MostListed = 8;

        private readonly float[] samples = new float[SampleCount];
        private readonly Dictionary<string, (int Count, float Peak)> heard = new Dictionary<string, (int, float)>();

        internal string Describe()
        {
            heard.Clear();
            Vector3? ears = Ears();
            foreach (AudioSource source in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (!source.isPlaying || source.mute || source.volume <= 0f || OutOfRange(source, ears)) continue;
                source.GetOutputData(samples, 0);
                float peak = SampleLevels.Peak(samples, 0, samples.Length);
                if (peak < QuietestPeak) continue;
                string clip = source.clip != null ? source.clip.name : "no clip";
                string name = $"{source.name} [{clip}]";
                heard.TryGetValue(name, out (int Count, float Peak) known);
                heard[name] = (known.Count + 1, Mathf.Max(known.Peak, peak));
            }
            if (heard.Count == 0) return "nothing";
            return string.Join(", ", heard.OrderByDescending(entry => entry.Value.Peak).Take(MostListed)
                .Select(entry => $"{entry.Key} x{entry.Value.Count} at {entry.Value.Peak.ToString("0.000", CultureInfo.InvariantCulture)}"));
        }

        private static Vector3? Ears()
        {
            foreach (AudioListener listener in UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (listener.isActiveAndEnabled) return listener.transform.position;
            return null;
        }

        private static bool OutOfRange(AudioSource source, Vector3? ears) =>
            ears is Vector3 position && source.spatialBlend >= 1f && Vector3.Distance(position, source.transform.position) > source.maxDistance;
    }
}
