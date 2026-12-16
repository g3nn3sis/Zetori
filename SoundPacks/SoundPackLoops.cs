// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using UnityEngine;
using Zetori.Base;

namespace Zetori.SoundPacks
{
    internal static class SoundPackLoops
    {
        private static readonly Dictionary<AudioSource, (AudioClip Original, AudioClip Replacement)> changed = new Dictionary<AudioSource, (AudioClip, AudioClip)>();

        [HarmonyPatch(typeof(TimeOfDayDependentAudio), nameof(TimeOfDayDependentAudio.SliceUpdate))]
        private static class RainPatch
        {
            static void Postfix(TimeOfDayDependentAudio __instance)
            {
                if (__instance.myWeather == BetterDayNightManager.WeatherType.Raining && __instance.includesAudio)
                    Apply(__instance.audioSources, PackCue.Rain);
            }
        }

        [HarmonyPatch(typeof(VolcanoEffects), "UpdateState")]
        private static class LavaPatch
        {
            static void Postfix(AudioSource[] ___lavaSurfaceAudioSrcs) => Apply(___lavaSurfaceAudioSrcs, PackCue.Lava);
        }

        private static void Apply(AudioSource[] sources, PackCue cue)
        {
            AudioClip? replacement = SoundPackPlayer.Clip(cue);
            if (replacement == null || sources == null) return;
            try
            {
                foreach (AudioSource source in sources)
                {
                    if (source == null || !source.loop || source.clip == null || changed.ContainsKey(source)) continue;
                    changed.Add(source, (source.clip, replacement));
                    Replace(source, replacement);
                }
            }
            catch (Exception e) { Log.ExceptionOnce("sound-pack-loop", e, "Changing ambient sound failed"); }
        }

        private static void Replace(AudioSource source, AudioClip clip)
        {
            bool playing = source.isPlaying;
            source.clip = clip;
            if (playing) source.Play();
        }

        internal static void Restore()
        {
            foreach (var entry in changed)
            {
                AudioSource source = entry.Key;
                try
                {
                    if (source != null && source.clip == entry.Value.Replacement) Replace(source, entry.Value.Original);
                }
                catch (Exception e) { Log.ExceptionOnce("sound-pack-restore", e, "Restoring ambient sound failed"); }
            }
            changed.Clear();
        }
    }
}
