// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using Zetori.Base;
using Zetori.Player;
using Zetori.TagManager;

namespace Zetori.SoundPacks
{
    internal static class SoundPackPatches
    {
        private static AudioClip Tap(AudioClip original, bool down)
        {
            if (original == null) return original!;
            AudioClip? step = down ? SoundPackPlayer.Clip(PackCue.Footstep) : null;
            return step ?? SoundPackPlayer.Clip(PackCue.Tap) ?? original;
        }

        [HarmonyPatch]
        private static class HandEffectPatch
        {
            private static readonly Type? Context = AccessTools.TypeByName("HandEffectContext");
            private static readonly MethodInfo? Sound = Context == null ? null : AccessTools.PropertyGetter(Context, "Sound");

            static bool Prepare()
            {
                if (Sound != null && AccessTools.Field(Context, "isDownTap") != null) return true;
                Log.WarningOnce("sound-pack-hand", "Custom hand effects are unavailable in this version.");
                return false;
            }

            static MethodBase TargetMethod() => Sound!;

            static void Postfix(ref AudioClip __result, bool ___isDownTap) => __result = Tap(__result, ___isDownTap);
        }

        [HarmonyPatch]
        private static class RigSoundPatch
        {
            private static readonly RoundSounds Rounds = new RoundSounds();
            private static readonly MethodInfo Play = AccessTools.Method(typeof(GTAudioSourceExtensions), nameof(GTAudioSourceExtensions.GTPlayOneShot), new[] { typeof(AudioSource), typeof(AudioClip), typeof(float) });

            static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(VRRig), nameof(VRRig.PlayTagSoundLocal));
                yield return AccessTools.Method(typeof(VRRig), nameof(VRRig.PlayHandTapLocal));
            }

            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
            {
                bool tag = original.Name == nameof(VRRig.PlayTagSoundLocal);
                MethodInfo replacement = AccessTools.Method(typeof(RigSoundPatch), tag ? nameof(PlayTag) : nameof(PlayTap));
                bool found = false;
                foreach (CodeInstruction instruction in instructions)
                {
                    if (instruction.Calls(Play))
                    {
                        found = true;
                        instruction.opcode = tag ? OpCodes.Ldarg_1 : OpCodes.Nop;
                        instruction.operand = null;
                        yield return instruction;
                        yield return new CodeInstruction(OpCodes.Call, replacement);
                    }
                    else yield return instruction;
                }
                if (!found) Log.Warning($"Custom audio unavailable for {original.Name} in this version.");
            }

            private static void PlayTap(AudioSource source, AudioClip original, float volume) =>
                source.GTPlayOneShot(Tap(original, true), volume);

            private static void PlayTag(AudioSource source, AudioClip original, float volume, int index)
            {
                AudioClip? custom = null;
                try
                {
                    var room = TagManagerControl.InInfectionRoom ? LiveRoom.Current : null;
                    PackCue? cue = Rounds.Observe(index, room, Time.unscaledTime);
                    if (cue.HasValue) custom = SoundPackPlayer.Clip(cue.Value);
                    if (custom == null && cue == PackCue.RoundStart) custom = SoundPackPlayer.Clip(PackCue.Tag);
                }
                catch (Exception e) { Log.ExceptionOnce("sound-pack-tag", e, "Choosing a tag sound failed"); }
                source.GTPlayOneShot(custom ?? original, volume);
            }
        }
    }
}
