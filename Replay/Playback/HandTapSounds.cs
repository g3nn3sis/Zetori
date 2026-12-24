// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;

namespace Zetori.Replay.Playback
{
    internal static class HandTapSounds
    {
        internal const float SpatialBlend = 1f;

        private static readonly Dictionary<string, AudioClip> byName = new Dictionary<string, AudioClip>();
        private static readonly HashSet<string> searched = new HashSet<string>();

        internal static AudioClip? Surface(int surface)
        {
            List<GTPlayer.MaterialData>? surfaces = GTPlayer.Instance != null ? GTPlayer.Instance.materialData : null;
            if (surfaces == null || surfaces.Count == 0) return null;
            GTPlayer.MaterialData data = surface >= 0 && surface < surfaces.Count ? surfaces[surface] : surfaces[0];
            return data.overrideAudio ? data.audio : surfaces[0].audio;
        }

        internal static AudioClip? Resolve(HandTap tap)
        {
            AudioClip? surface = Surface(tap.Surface);
            if (!tap.OverridesSound || tap.OverrideClip.Length == 0) return surface;
            return Named(tap.OverrideClip) ?? surface;
        }

        private static AudioClip? Named(string name)
        {
            if (byName.TryGetValue(name, out AudioClip cached))
            {
                if (cached != null) return cached;
                byName.Remove(name);
                searched.Remove(name);
            }
            if (!searched.Add(name)) return null;
            foreach (AudioClip clip in Resources.FindObjectsOfTypeAll<AudioClip>())
            {
                if (clip == null || clip.name != name) continue;
                byName[name] = clip;
                return clip;
            }
            return null;
        }
    }
}
